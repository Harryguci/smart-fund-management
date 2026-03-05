"""RAG documents and query endpoints."""

import asyncio
import logging
from typing import Annotated

from fastapi import APIRouter, Depends, File, HTTPException, UploadFile

from app.core.config import settings
from app.core.security import UserContext, require_finance_admin
from app.db.session import AsyncSessionLocal, get_db
from app.db.repositories.document_repository import DocumentRepository
from app.schemas.rag import (
    RagAnswerResponse,
    RagDocumentsResponse,
    RagDocumentItem,
    RagQueryRequest,
    RagSourceItem,
)
from app.integrations.rabbitmq import publish_rag_query_completed
from app.services.document_store import save_document
from app.services.ingestion_service import ingest_document
from app.services.rag_service import query_fund

logger = logging.getLogger(__name__)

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


async def _get_session():
    if AsyncSessionLocal is None:
        return None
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
        docs = await repo.list_by_fund(fund_id)
        return RagDocumentsResponse(
            documents=[
                RagDocumentItem(
                    documentId=d.id,
                    title=d.title,
                    uploadedAt=d.uploaded_at.isoformat() + "Z"
                    if d.uploaded_at
                    else "",
                    docType=d.doc_type,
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
    if not settings.OPENAI_API_KEY:
        raise HTTPException(
            status_code=503,
            detail="Embedding service is not configured. Set OPENAI_API_KEY.",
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

    doc_id, storage_path = save_document(fund_id, content, file.filename or "document.pdf")
    title = file.filename or "document.pdf"

    async with AsyncSessionLocal() as session:
        repo = DocumentRepository(session)
        doc = await repo.create(
            doc_id=doc_id,
            fund_id=fund_id,
            title=title,
            storage_path=storage_path,
            doc_type="pdf",
        )
        ok = await ingest_document(
            doc_id=doc_id,
            fund_id=fund_id,
            title=title,
            storage_path=storage_path,
            session=session,
        )
        if not ok:
            # Document saved but ingestion failed - still return doc metadata
            logger.warning("Ingestion failed for document %s", doc_id)

    return RagDocumentItem(
        documentId=doc.id,
        title=doc.title,
        uploadedAt=doc.uploaded_at.isoformat() + "Z" if doc.uploaded_at else "",
        docType=doc.doc_type,
    )


@router.post(
    "/{fund_id}/query",
    response_model=RagAnswerResponse,
    summary="Ask a question about fund documents",
)
async def post_fund_query(
    fund_id: str,
    body: RagQueryRequest,
    current_user: UserContext = Depends(require_finance_admin),
) -> RagAnswerResponse:
    """
    Answer a natural language question using indexed documents for a fund.
    """
    if not settings.DATABASE_URL or AsyncSessionLocal is None:
        return RagAnswerResponse(
            answer="Document storage is not configured. Set DATABASE_URL to enable Q&A.",
            confidence=0.0,
            sources=[],
        )
    if not settings.OPENAI_API_KEY:
        return RagAnswerResponse(
            answer="Embedding and LLM services are not configured. Set OPENAI_API_KEY to enable Q&A.",
            confidence=0.0,
            sources=[],
        )

    async with AsyncSessionLocal() as session:
        answer, confidence, sources = await query_fund(
            fund_id=fund_id,
            question=body.question,
            session=session,
        )

    response = RagAnswerResponse(
        answer=answer,
        confidence=round(confidence, 2),
        sources=[
            RagSourceItem(
                documentId=doc_id,
                title=doc_title,
                page=page,
                snippet=snippet,
            )
            for doc_id, doc_title, page, snippet in sources
        ],
    )

    asyncio.create_task(
        publish_rag_query_completed(
            fund_id=fund_id,
            question=body.question,
            confidence=response.confidence,
            source_count=len(response.sources),
        )
    )

    return response
