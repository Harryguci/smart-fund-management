"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import rag

api_router = APIRouter()

api_router.include_router(
    rag.router,
    prefix="/funds",
    tags=["rag"],
)
