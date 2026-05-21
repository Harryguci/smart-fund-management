"""Anonymous guest RAG endpoints for the public landing experience."""

from __future__ import annotations

import logging

from fastapi import APIRouter, HTTPException

from app.core.config import settings
from app.db.repositories.document_repository import DocumentRepository
from app.db.session import get_async_session_local
from app.schemas.rag import (
    RagAnswerResponse,
    RagPublicFundItem,
    RagPublicFundsResponse,
    RagPublicQueryRequest,
    RagQueryRequest,
)
from app.services.query_orchestrator import execute_fund_query

logger = logging.getLogger(__name__)

router = APIRouter()
GUEST_USER_ID = "guest"


@router.get(
    "/funds",
    response_model=RagPublicFundsResponse,
    summary="List funds available for guest Q&A",
)
async def get_public_funds() -> RagPublicFundsResponse:
    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        return RagPublicFundsResponse(funds=[])

    async with session_factory() as session:
        repo = DocumentRepository(session)
        rows = await repo.list_public_funds()

    return RagPublicFundsResponse(
        funds=[
            RagPublicFundItem(fundId=fund_id, documentCount=doc_count)
            for fund_id, doc_count in rows
        ]
    )


@router.post(
    "/query",
    response_model=RagAnswerResponse,
    summary="Ask a question as a guest (indexed public documents only)",
)
async def post_public_query(body: RagPublicQueryRequest) -> RagAnswerResponse:
    fund_id = (body.fundId or "").strip()
    question = (body.question or "").strip()
    if not fund_id:
        raise HTTPException(status_code=400, detail="fundId is required.")
    if not question:
        raise HTTPException(status_code=400, detail="question is required.")

    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        return RagAnswerResponse(
            answer="Document storage is not configured. Set DATABASE_URL to enable Q&A.",
            confidence=0.0,
            sources=[],
        )

    async with session_factory() as session:
        repo = DocumentRepository(session)
        tenant_id = await repo.resolve_public_fund_tenant(fund_id)

    if not tenant_id:
        return RagAnswerResponse(
            answer=(
                "No indexed public documents are available for this fund yet. "
                "Try another fund or sign in for the full agent experience."
            ),
            confidence=0.0,
            sources=[],
            conversationId=body.conversationId,
            disclaimer="Guest mode uses public fund documents only.",
        )

    query_body = RagQueryRequest(
        question=question,
        conversationId=body.conversationId,
        language=body.language,
        context={"focus": "documents", "documentOnly": True},
        useWebSearch=False,
    )

    try:
        return await execute_fund_query(
            fund_id=fund_id,
            body=query_body,
            tenant_id=tenant_id,
            user_id=GUEST_USER_ID,
            authorization=None,
            session_factory=session_factory,
            audience="guest",
        )
    except Exception as exc:
        logger.error("Unhandled guest RAG query error: %s", exc, exc_info=True)
        return RagAnswerResponse(
            answer=(
                "An internal error occurred while processing your question. "
                "The issue has been logged."
            ),
            confidence=0.0,
            sources=[],
            conversationId=body.conversationId,
            disclaimer="Guest mode uses public fund documents only.",
        )
