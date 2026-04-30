"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import rag, embeddings

api_router = APIRouter()

api_router.include_router(
    rag.router,
    prefix="/funds",
    tags=["rag"],
)

api_router.include_router(
    embeddings.router,
    prefix="/embeddings",
    tags=["embeddings"],
)

