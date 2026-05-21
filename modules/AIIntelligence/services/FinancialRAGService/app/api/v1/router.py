"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import agent_card, embeddings, investor_rag, public_rag, rag

api_router = APIRouter()

api_router.include_router(agent_card.router, tags=["agent"])

api_router.include_router(
    public_rag.router,
    prefix="/public",
    tags=["public-rag"],
)

api_router.include_router(
    rag.router,
    prefix="/funds",
    tags=["rag"],
)

api_router.include_router(
    investor_rag.router,
    prefix="/investor/funds",
    tags=["investor-rag"],
)

api_router.include_router(
    embeddings.router,
    prefix="/embeddings",
    tags=["embeddings"],
)

