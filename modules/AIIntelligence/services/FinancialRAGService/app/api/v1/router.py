"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import rag, embeddings, investor_rag

api_router = APIRouter()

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

