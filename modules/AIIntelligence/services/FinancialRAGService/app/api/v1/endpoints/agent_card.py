"""Minimal agent capability manifest (SmartFund internal; A2A-style discovery)."""

from __future__ import annotations

from datetime import datetime, timezone

from fastapi import APIRouter

from app.core.config import settings
from app.db.repositories.document_repository import DocumentRepository
from app.db.repositories.query_log_repository import QueryLogRepository
from app.db.session import get_async_session_local
from app.schemas.rag import RagPublicStatsResponse

router = APIRouter()


@router.get("/agent-card.json", tags=["agent"])
async def get_agent_card_json():
    """
    Machine-readable capability card for orchestrators and future A2A-style integration.
    Does not replace authenticated product APIs; documents routes and auth expectations.
    """
    base = "/api/v1"
    return {
        "name": "smartfund-financial-rag",
        "title": settings.APP_NAME,
        "version": settings.APP_VERSION,
        "protocol": "smartfund-agent-manifest-v1",
        "auth": {
            "type": "bearer_jwt",
            "note": "Requests typically arrive via API Gateway with end-user JWT forwarded to upstream fund/market/news APIs.",
        },
        "capabilities": [
            {
                "id": "fund_qa",
                "description": "Ask questions about a fund using PDF chunks, optional ETL snapshots, and live gateway context.",
                "http": {
                    "method": "POST",
                    "path": f"{base}/funds/{{fundId}}/query",
                },
            },
            {
                "id": "fund_documents_list",
                "description": "List uploaded fund documents and ingestion status.",
                "http": {"method": "GET", "path": f"{base}/funds/{{fundId}}/documents"},
            },
            {
                "id": "embeddings",
                "description": "Compute embedding vectors (used by ETL and internal clients).",
                "http": {"method": "POST", "path": f"{base}/embeddings"},
            },
            {
                "id": "investor_fund_qa",
                "description": "Investor-scoped fund Q&A (holdings-aware).",
                "http": {"method": "POST", "path": f"{base}/investor/funds/{{fundId}}/query"},
            },
            {
                "id": "guest_fund_qa",
                "description": "Anonymous guest Q&A over indexed public fund documents.",
                "http": {"method": "POST", "path": f"{base}/public/query"},
            },
            {
                "id": "guest_public_funds",
                "description": "List funds with indexed public documents for guest chat.",
                "http": {"method": "GET", "path": f"{base}/public/funds"},
            },
        ],
        "health": {
            "liveness": "/health",
            "readiness": "/health/ready",
        },
        "documentation": "/docs",
    }


@router.get("/public/stats", response_model=RagPublicStatsResponse, tags=["agent"])
async def get_public_stats() -> RagPublicStatsResponse:
    session_factory = get_async_session_local()
    ai_ready = not (
        settings.validate_embedding_provider_config()
        + settings.validate_llm_provider_config()
    )

    if not settings.DATABASE_URL or session_factory is None:
        return RagPublicStatsResponse(
            agentName="smartfund-financial-rag",
            version=settings.APP_VERSION,
            aiReady=ai_ready,
        )

    utc_now = datetime.now(timezone.utc)
    utc_midnight = utc_now.replace(hour=0, minute=0, second=0, microsecond=0)

    async with session_factory() as session:
        document_repo = DocumentRepository(session)
        query_log_repo = QueryLogRepository(session)
        indexed_documents = await document_repo.count_ready_public_documents()
        indexed_funds = await document_repo.count_public_funds_with_ready_documents()
        total_queries = await query_log_repo.count_all()
        queries_today = await query_log_repo.count_since(utc_midnight)

    return RagPublicStatsResponse(
        agentName="smartfund-financial-rag",
        version=settings.APP_VERSION,
        aiReady=ai_ready,
        indexedDocuments=indexed_documents,
        indexedFunds=indexed_funds,
        totalQueries=total_queries,
        queriesToday=queries_today,
    )
