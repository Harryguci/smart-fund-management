"""API v1 router configuration."""

from fastapi import APIRouter
from app.api.v1.endpoints import sentiment

api_router = APIRouter()

# Include sentiment endpoints
api_router.include_router(
    sentiment.router,
    prefix="/sentiment",
    tags=["sentiment"],
)
