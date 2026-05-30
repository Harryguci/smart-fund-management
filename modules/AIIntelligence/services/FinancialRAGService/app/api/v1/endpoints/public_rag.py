"""Anonymous guest RAG endpoints for the public landing experience."""

from __future__ import annotations

import logging

from fastapi import APIRouter, HTTPException

from sqlalchemy import text

from app.core.config import settings
from app.db.etl_session import get_etl_session_local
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


async def _list_etl_fund_ids() -> list[str]:
    """Fund ids with structured ETL snapshots (guest knowledge base)."""
    session_factory = get_etl_session_local()
    if not settings.ETL_DATABASE_URL or session_factory is None:
        return []

    try:
        async with session_factory() as session:
            result = await session.execute(
                text(
                    """
                    SELECT DISTINCT fund_id
                    FROM ai.fund_snapshots
                    WHERE tenant_id = :tenant_id
                    ORDER BY fund_id ASC
                    """
                ),
                {"tenant_id": settings.DEFAULT_TENANT_ID},
            )
            return [str(row[0]) for row in result.all() if row[0]]
    except Exception as exc:
        logger.warning("Failed to list ETL funds for guest RAG: %s", exc, exc_info=True)
        return []


@router.get(
    "/funds",
    response_model=RagPublicFundsResponse,
    summary="List funds available for guest Q&A",
)
async def get_public_funds() -> RagPublicFundsResponse:
    session_factory = get_async_session_local()
    if not settings.DATABASE_URL or session_factory is None:
        return RagPublicFundsResponse(funds=[])

    funds_by_id: dict[str, int] = {}
    if session_factory is not None:
        async with session_factory() as session:
            repo = DocumentRepository(session)
            for fund_id, doc_count in await repo.list_public_funds():
                funds_by_id[fund_id] = doc_count

    for fund_id in await _list_etl_fund_ids():
        funds_by_id.setdefault(fund_id, 0)

    return RagPublicFundsResponse(
        funds=[
            RagPublicFundItem(fundId=fund_id, documentCount=doc_count)
            for fund_id, doc_count in sorted(funds_by_id.items())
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
        tenant_id = settings.DEFAULT_TENANT_ID

    guest_context = {"view": "public"}
    if isinstance(body.context, dict):
        guest_context = {**guest_context, **body.context}

    query_body = RagQueryRequest(
        question=question,
        conversationId=body.conversationId,
        language=body.language,
        context=guest_context,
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
            disclaimer="AI-generated answer from public fund knowledge, ETL data, and news.",
        )
