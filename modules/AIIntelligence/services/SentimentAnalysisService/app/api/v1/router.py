"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import jobs, sentiment

api_router = APIRouter()

# Include sentiment endpoints
api_router.include_router(
    sentiment.router,
    prefix="/sentiment",
    tags=["sentiment"],
)

api_router.include_router(
    sentiment.internal_router,
    prefix="/internal/sentiment",
    tags=["sentiment-internal"],
)

api_router.include_router(
    sentiment.public_router,
    prefix="/sentiment/public",
    tags=["sentiment-public"],
)

# Background job status endpoints
api_router.include_router(
    jobs.router,
    prefix="/jobs",
    tags=["jobs"],
)
