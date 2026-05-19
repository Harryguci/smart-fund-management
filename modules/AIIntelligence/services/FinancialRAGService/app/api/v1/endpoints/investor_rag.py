"""Investor-scoped RAG documents and query endpoints."""

import logging
from typing import Annotated

from fastapi import APIRouter, Depends, File, HTTPException, Request, UploadFile

from app.core.config import settings
from app.core.security import UserContext, require_investor
from app.db.repositories.document_repository import DocumentRepository
from app.db.session import get_async_session_local
from app.schemas.rag import (
    RagAnswerResponse,
    RagDocumentItem,
    RagDocumentsResponse,
    RagQueryRequest,
)
from app.services.document_store import delete_document, save_document
from app.services.ingestion_queue import IngestionJob
from app.services.investor_fund_access_client import (
    INVESTOR_PRIVATE_DOC_TYPE,
    assert_investor_has_fund_access,
)
from app.services.query_orchestrator import execute_fund_query
from app.services.runtime import ingestion_queue

logger = logging.getLogger(__name__)

router = APIRouter()


@router.get(
    "/{fund_id}/documents",
    response_model=RagDocumentsResponse,
    summary="List documents visible to the investor for a fund",
)
async def get_investor_fund_documents(
    fund_id: str,
    request: Request,
    current_user: UserContext = Depends(require_investor),
) -> RagDocumentsResponse:
    authorization = request.headers.get("Authorization")
    await assert_investor_has_fund_access(fund_id, authorization)

    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        return RagDocumentsResponse(documents=[])

    async with session_factory() as session:
        repo = DocumentRepository(session)
        docs = await repo.list_by_fund(
            fund_id,
            tenant_id=current_user.tenant_id,
            investor_user_id=current_user.sub,
        )
        return RagDocumentsResponse(
            documents=[
                RagDocumentItem(
                    documentId=d.id,
                    title=d.title,
                    uploadedAt=d.uploaded_at.isoformat() + "Z" if d.uploaded_at else "",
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
    summary="Upload a private PDF document for investor Q&A",
    status_code=201,
)
async def post_investor_fund_document(
    fund_id: str,
    request: Request,
    file: Annotated[UploadFile, File()],
    current_user: UserContext = Depends(require_investor),
) -> RagDocumentItem:
    authorization = request.headers.get("Authorization")
    await assert_investor_has_fund_access(fund_id, authorization)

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
        raise HTTPException(status_code=400, detail="Only PDF files are accepted.")

    content = await file.read()
    if len(content) < 10:
        raise HTTPException(status_code=400, detail="File appears to be empty or invalid.")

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
            doc_type=INVESTOR_PRIVATE_DOC_TYPE,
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
    summary="Ask a question about fund documents (investor)",
)
async def post_investor_fund_query(
    fund_id: str,
    body: RagQueryRequest,
    request: Request,
    current_user: UserContext = Depends(require_investor),
) -> RagAnswerResponse:
    authorization = request.headers.get("Authorization")
    await assert_investor_has_fund_access(fund_id, authorization)

    session_factory = get_async_session_local()
    try:
        return await execute_fund_query(
            fund_id=fund_id,
            body=body,
            tenant_id=current_user.tenant_id,
            user_id=current_user.sub,
            authorization=authorization,
            session_factory=session_factory,
            audience="investor",
        )
    except Exception as exc:
        logger.error("Unhandled investor RAG query error: %s", exc, exc_info=True)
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
    summary="Delete an investor's private uploaded document",
    status_code=204,
)
async def delete_investor_fund_document(
    fund_id: str,
    document_id: str,
    request: Request,
    current_user: UserContext = Depends(require_investor),
):
    authorization = request.headers.get("Authorization")
    await assert_investor_has_fund_access(fund_id, authorization)

    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        raise HTTPException(
            status_code=503,
            detail="Document storage is not configured. Set DATABASE_URL.",
        )

    async with session_factory() as session:
        repo = DocumentRepository(session)
        doc = await repo.get_by_id(document_id, tenant_id=current_user.tenant_id)
        if not doc or doc.fund_id != fund_id:
            raise HTTPException(status_code=404, detail="Document not found")
        if doc.doc_type != INVESTOR_PRIVATE_DOC_TYPE or doc.uploaded_by != current_user.sub:
            raise HTTPException(
                status_code=403,
                detail="You can only delete documents you uploaded.",
            )

        try:
            delete_document(doc.storage_path)
        except Exception as exc:
            logger.warning("Failed to delete storage file for %s: %s", document_id, exc)

        await repo.delete_by_id(document_id, tenant_id=current_user.tenant_id)

    return None
