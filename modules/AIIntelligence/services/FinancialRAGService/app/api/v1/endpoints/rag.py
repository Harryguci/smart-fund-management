"""RAG documents and query endpoints."""

import asyncio
import json
import logging
import time
from typing import Annotated
from pathlib import Path

from fastapi import APIRouter, Depends, File, HTTPException, Request, UploadFile

from app.core.config import settings
from app.core.security import UserContext, require_finance_admin
from app.db.session import AsyncSessionLocal, get_db
from app.db.repositories.document_repository import DocumentRepository
from app.db.repositories.query_log_repository import QueryLogRepository
from app.schemas.rag import (
    RagAnswerResponse,
    RagDocumentsResponse,
    RagDocumentItem,
    RagQueryRequest,
    RagSourceItem,
)
from app.integrations.rabbitmq import publish_rag_query_completed
from app.services.document_store import save_document, delete_document
from app.services.ingestion_queue import IngestionJob
from app.services.runtime import ingestion_queue
from app.services.fund_facts_client import (
    fetch_fund_facts_summary_text,
    format_client_context_dict,
)
from app.services.rag_service import query_fund

logger = logging.getLogger(__name__)
_DEBUG_LOG_PATH = Path("debug-cd80e8.log")


def _debug_log(*, run_id: str, hypothesis_id: str, location: str, message: str, data: dict):
    payload = {
        "sessionId": "cd80e8",
        "runId": run_id,
        "hypothesisId": hypothesis_id,
        "location": location,
        "message": message,
        "data": data,
        "timestamp": int(time.time() * 1000),
    }
    try:
        _DEBUG_LOG_PATH.parent.mkdir(parents=True, exist_ok=True)
        with _DEBUG_LOG_PATH.open("a", encoding="utf-8") as f:
            f.write(json.dumps(payload, ensure_ascii=False) + "\n")
    except Exception:
        pass

router = APIRouter()

PLACEHOLDER_ANSWER = (
    "No documents are indexed for this fund yet. "
    "Upload and index documents to enable Q&A."
)


def _require_db():
    """Dependency that raises if DB is not configured."""
    if not settings.DATABASE_URL or AsyncSessionLocal is None:
        raise HTTPException(
            status_code=503,
            detail="Document storage is not configured. Set DATABASE_URL.",
        )


def _ai_config_issues() -> list[str]:
    return settings.validate_embedding_provider_config() + settings.validate_llm_provider_config()


def _normalize_source_item(source) -> dict:
    """Normalize legacy tuple sources and new structured source dictionaries."""
    if isinstance(source, dict):
        return source

    if isinstance(source, tuple):
        return {
            "documentId": source[0] if len(source) > 0 else "",
            "title": source[1] if len(source) > 1 else "",
            "page": source[2] if len(source) > 2 else 1,
            "snippet": source[3] if len(source) > 3 else "",
            "score": source[4] if len(source) > 4 else None,
            "chunkId": source[5] if len(source) > 5 else None,
            "sourceType": source[6] if len(source) > 6 else "document",
            "url": source[7] if len(source) > 7 else None,
            "displayUrl": source[8] if len(source) > 8 else None,
            "publishedAt": source[9] if len(source) > 9 else None,
        }

    return {
        "documentId": getattr(source, "documentId", ""),
        "title": getattr(source, "title", ""),
        "page": getattr(source, "page", 1),
        "snippet": getattr(source, "snippet", ""),
        "score": getattr(source, "score", None),
        "chunkId": getattr(source, "chunkId", None),
        "sourceType": getattr(source, "sourceType", "document"),
        "url": getattr(source, "url", None),
        "displayUrl": getattr(source, "displayUrl", None),
        "publishedAt": getattr(source, "publishedAt", None),
    }


async def _get_session():
    if AsyncSessionLocal is None:
        return
    async with AsyncSessionLocal() as session:
        yield session


@router.get(
    "/{fund_id}/documents",
    response_model=RagDocumentsResponse,
    summary="List indexed documents for a fund",
)
async def get_fund_documents(
    fund_id: str,
    current_user: UserContext = Depends(require_finance_admin),
) -> RagDocumentsResponse:
    """
    List documents that have been indexed for a fund.
    """
    if not settings.DATABASE_URL or AsyncSessionLocal is None:
        return RagDocumentsResponse(documents=[])

    async with AsyncSessionLocal() as session:
        repo = DocumentRepository(session)
        docs = await repo.list_by_fund(fund_id, tenant_id=current_user.tenant_id)
        return RagDocumentsResponse(
            documents=[
                RagDocumentItem(
                    documentId=d.id,
                    title=d.title,
                    uploadedAt=d.uploaded_at.isoformat() + "Z"
                    if d.uploaded_at
                    else "",
                    docType=d.doc_type,
                    status=d.status,
                    errorMessage=d.error_message,
                )
                for d in docs
            ]
        )


@router.post(
    "/{fund_id}/documents",
    response_model=RagDocumentItem,
    summary="Upload and index a PDF document",
    status_code=201,
)
async def post_fund_document(
    fund_id: str,
    file: Annotated[UploadFile, File()],
    current_user: UserContext = Depends(require_finance_admin),
) -> RagDocumentItem:
    """
    Upload a PDF document for a fund. The document is stored, chunked, embedded, and indexed for Q&A.
    """
    if not settings.DATABASE_URL or AsyncSessionLocal is None:
        raise HTTPException(
            status_code=503,
            detail="Document storage is not configured. Set DATABASE_URL.",
        )
    ai_issues = settings.validate_embedding_provider_config()
    if ai_issues:
        raise HTTPException(
            status_code=503,
            detail=(
                "Embedding service is not configured. "
                f"Resolve: {', '.join(ai_issues)}."
            ),
        )

    if not file.filename or not file.filename.lower().endswith(".pdf"):
        raise HTTPException(
            status_code=400,
            detail="Only PDF files are accepted.",
        )

    content = await file.read()
    if len(content) < 10:
        raise HTTPException(
            status_code=400,
            detail="File appears to be empty or invalid.",
        )

    doc_id, storage_path = save_document(
        fund_id,
        content,
        file.filename or "document.pdf",
        tenant_id=current_user.tenant_id,
    )
    title = file.filename or "document.pdf"

    async with AsyncSessionLocal() as session:
        repo = DocumentRepository(session)
        doc = await repo.create(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=current_user.tenant_id,
            title=title,
            storage_path=storage_path,
            doc_type="pdf",
            status="processing",
            uploaded_by=current_user.sub,
        )
    await ingestion_queue.enqueue(
        IngestionJob(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=current_user.tenant_id,
            title=title,
            storage_path=storage_path,
        )
    )

    return RagDocumentItem(
        documentId=doc.id,
        title=doc.title,
        uploadedAt=doc.uploaded_at.isoformat() + "Z" if doc.uploaded_at else "",
        docType=doc.doc_type,
        status=doc.status,
        errorMessage=doc.error_message,
    )


@router.post(
    "/{fund_id}/query",
    response_model=RagAnswerResponse,
    summary="Ask a question about fund documents",
)
async def post_fund_query(
    fund_id: str,
    body: RagQueryRequest,
    request: Request,
    current_user: UserContext = Depends(require_finance_admin),
) -> RagAnswerResponse:
    """
    Answer a natural language question using live fund metrics (when configured),
    optional UI context, and indexed fund documents.
    """
    # #region agent log
    _debug_log(
        run_id="diagnose-request-path",
        hypothesis_id="H11",
        location="app/api/v1/endpoints/rag.py:post_fund_query:entry",
        message="Received fund query request",
        data={
            "fund_id": fund_id,
            "has_db_session_factory": AsyncSessionLocal is not None,
            "has_database_url": bool(settings.DATABASE_URL),
            "question_len": len(body.question or ""),
        },
    )
    # #endregion
    if not settings.DATABASE_URL or AsyncSessionLocal is None:
        return RagAnswerResponse(
            answer="Document storage is not configured. Set DATABASE_URL to enable Q&A.",
            confidence=0.0,
            sources=[],
        )
    ai_issues = _ai_config_issues()
    if ai_issues:
        # #region agent log
        _debug_log(
            run_id="diagnose-request-path",
            hypothesis_id="H12",
            location="app/api/v1/endpoints/rag.py:post_fund_query:ai_config_issues",
            message="Returning early due to AI config issues",
            data={"issues": ai_issues},
        )
        # #endregion
        return RagAnswerResponse(
            answer=(
                "AI services are not configured. "
                f"Resolve: {', '.join(ai_issues)}."
            ),
            confidence=0.0,
            sources=[],
        )

    authorization = request.headers.get("Authorization")
    fund_facts_text = await fetch_fund_facts_summary_text(fund_id, authorization)
    client_context_text = (
        format_client_context_dict(body.context) if body.context else None
    )

    started = time.perf_counter()
    web_search_enabled = bool(body.useWebSearch)
    web_search_query = None
    web_search_freshness = body.webSearchFreshness
    web_search_max_results = body.webSearchMaxResults
    if isinstance(body.context, dict):
        web_search_enabled = web_search_enabled or bool(body.context.get("useWebSearch"))
        web_search_query = body.context.get("webSearchQuery")
        web_search_freshness = body.context.get("webSearchFreshness", web_search_freshness)
        web_search_max_results = body.context.get("webSearchMaxResults", web_search_max_results)

    async with AsyncSessionLocal() as session:
        answer, confidence, sources = await query_fund(
            fund_id=fund_id,
            tenant_id=current_user.tenant_id,
            question=body.question,
            session=session,
            language=body.language,
            query_context=body.context,
            use_web_search=web_search_enabled,
            web_search_query=web_search_query,
            web_search_freshness=web_search_freshness,
            web_search_max_results=web_search_max_results,
            fund_facts_text=fund_facts_text,
            client_context_text=client_context_text,
        )
    latency_ms = (time.perf_counter() - started) * 1000

    response = RagAnswerResponse(
        answer=answer,
        confidence=round(confidence, 2),
        conversationId=body.conversationId,
        latencyMs=round(latency_ms, 2),
        disclaimer="AI-generated answer. Verify with cited sources before acting.",
        sources=[
            RagSourceItem(
                documentId=source["documentId"],
                title=source["title"],
                page=source["page"],
                snippet=source["snippet"],
                score=source.get("score"),
                chunkId=source.get("chunkId"),
                sourceType=source.get("sourceType", "document"),
                url=source.get("url"),
                displayUrl=source.get("displayUrl"),
                publishedAt=source.get("publishedAt"),
            )
            for source in (_normalize_source_item(src) for src in sources)
        ],
    )

    asyncio.create_task(
        publish_rag_query_completed(
            fund_id=fund_id,
            question=body.question,
            confidence=response.confidence,
            source_count=len(response.sources),
            language=body.language,
        )
    )

    # Best-effort persistence of Q&A logs for offline evaluation/model optimization.
    try:
        async with AsyncSessionLocal() as log_session:
            log_repo = QueryLogRepository(log_session)
            await log_repo.create(
                fund_id=fund_id,
                tenant_id=current_user.tenant_id,
                user_id=current_user.sub,
                conversation_id=body.conversationId,
                question=body.question,
                answer=response.answer,
                confidence=response.confidence,
                latency_ms=response.latencyMs,
                sources=[
                    {
                        "documentId": src.documentId,
                        "title": src.title,
                        "page": src.page,
                        "snippet": src.snippet,
                        "score": src.score,
                        "chunkId": src.chunkId,
                        "sourceType": src.sourceType,
                        "url": src.url,
                        "displayUrl": src.displayUrl,
                        "publishedAt": src.publishedAt,
                    }
                    for src in response.sources
                ],
                language=body.language,
            )
    except Exception as e:
        logger.warning("Failed to persist RAG query log: %s", e, exc_info=True)

    return response


@router.delete(
    "/{fund_id}/documents/{document_id}",
    summary="Delete an indexed document (also stops in-progress ingestion)",
    status_code=204,
)
async def delete_fund_document(
    fund_id: str,
    document_id: str,
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    Delete a document and its chunks from the database and storage.
    Also revokes any in-progress Celery ingestion task for this document.
    """
    if not settings.DATABASE_URL or AsyncSessionLocal is None:
        raise HTTPException(
            status_code=503,
            detail="Document storage is not configured. Set DATABASE_URL.",
        )

    # Revoke any in-progress Celery task for this document
    try:
        from app.tasks import celery_app
        from celery.task.control import revoke

        # Find and revoke any active tasks for this document
        insp = celery_app.control.inspect()
        active_tasks = insp.active() or {}
        for worker, tasks in active_tasks.items():
            for task in tasks:
                if task.get("request", {}).get("name") == "ingest_document":
                    args = task.get("args", [])
                    if args and args[0] == document_id:
                        task_id = task.get("id")
                        revoke(task_id, terminate=True, signal="SIGKILL")
                        logger.info(
                            "Revoked Celery task %s for document %s",
                            task_id, document_id,
                        )

        # Also revoke from scheduled/reserved queues
        reserved_tasks = insp.reserved() or {}
        for worker, tasks in reserved_tasks.items():
            for task in tasks:
                args = task.get("args", [])
                if args and args[0] == document_id:
                    task_id = task.get("id")
                    revoke(task_id, terminate=False)
                    logger.info(
                        "Revoked reserved Celery task %s for document %s",
                        task_id, document_id,
                    )
    except Exception as e:
        logger.warning("Failed to revoke Celery tasks for %s: %s", document_id, e)

    async with AsyncSessionLocal() as session:
        repo = DocumentRepository(session)
        doc = await repo.get_by_id(document_id, tenant_id=current_user.tenant_id)
        if not doc:
            raise HTTPException(status_code=404, detail="Document not found")

        # Delete from storage
        try:
            delete_document(doc.storage_path)
        except Exception as e:
            logger.warning("Failed to delete storage file for %s: %s", document_id, e)

        # Delete from database (cascades to chunks via FK)
        await repo.delete_by_id(document_id, tenant_id=current_user.tenant_id)

    return None
