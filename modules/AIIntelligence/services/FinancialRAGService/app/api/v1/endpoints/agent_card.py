"""Minimal agent capability manifest (SmartFund internal; A2A-style discovery)."""

from __future__ import annotations

from fastapi import APIRouter

from app.core.config import settings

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
        ],
        "health": {
            "liveness": "/health",
            "readiness": "/health/ready",
        },
        "documentation": "/docs",
    }
