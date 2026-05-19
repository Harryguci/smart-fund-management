"""RAG documents and query endpoints."""

import logging
from typing import Annotated

from fastapi import APIRouter, Depends, File, HTTPException, Request, UploadFile

from app.core.config import settings
from app.core.security import UserContext, require_finance_admin
from app.db.session import get_async_session_local
from app.db.repositories.document_repository import DocumentRepository
from app.schemas.rag import (
    RagAnswerResponse,
    RagDocumentsResponse,
    RagDocumentItem,
    RagQueryRequest,
)
from app.services.document_store import save_document, delete_document
from app.services.ingestion_queue import IngestionJob
from app.services.runtime import ingestion_queue
from app.services.query_orchestrator import execute_fund_query

logger = logging.getLogger(__name__)

router = APIRouter()

PLACEHOLDER_ANSWER = (
    "No documents are indexed for this fund yet. "
    "Upload and index documents to enable Q&A."
)


def _require_db():
    """Dependency that raises if DB is not configured."""
    if not settings.DATABASE_URL or get_async_session_local() is None:
        raise HTTPException(
            status_code=503,
            detail="Document storage is not configured. Set DATABASE_URL.",
        )


def _ai_config_issues() -> list[str]:
    return settings.validate_embedding_provider_config() + settings.validate_llm_provider_config()


async def _get_session():
    session_factory = get_async_session_local()
    if session_factory is None:
        return
    async with session_factory() as session:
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
    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        return RagDocumentsResponse(documents=[])

    async with session_factory() as session:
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
    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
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

    async with session_factory() as session:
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
    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        return RagAnswerResponse(
            answer="Document storage is not configured. Set DATABASE_URL to enable Q&A.",
            confidence=0.0,
            sources=[],
        )
    try:
        ai_issues = _ai_config_issues()
        if ai_issues:
            return RagAnswerResponse(
                answer=(
                    "AI services are not configured. "
                    f"Resolve: {', '.join(ai_issues)}."
                ),
                confidence=0.0,
                sources=[],
            )

        authorization = request.headers.get("Authorization")
        return await execute_fund_query(
            fund_id=fund_id,
            body=body,
            tenant_id=current_user.tenant_id,
            user_id=current_user.sub,
            authorization=authorization,
            session_factory=session_factory,
            audience="admin",
        )
    except Exception as exc:
        logger.error("Unhandled exception while processing RAG query: %s", exc, exc_info=True)
        return RagAnswerResponse(
            answer=(
                "An internal error occurred while processing your question. "
                "The issue has been logged."
            ),
            confidence=0.0,
            conversationId=body.conversationId,
            sources=[],
        )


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
    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        raise HTTPException(
            status_code=503,
            detail="Document storage is not configured. Set DATABASE_URL.",
        )

    try:
        from app.tasks import celery_app
        from celery.task.control import revoke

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

    async with session_factory() as session:
        repo = DocumentRepository(session)
        doc = await repo.get_by_id(document_id, tenant_id=current_user.tenant_id)
        if not doc:
            raise HTTPException(status_code=404, detail="Document not found")

        try:
            delete_document(doc.storage_path)
        except Exception as e:
            logger.warning("Failed to delete storage file for %s: %s", document_id, e)

        await repo.delete_by_id(document_id, tenant_id=current_user.tenant_id)

    return None
