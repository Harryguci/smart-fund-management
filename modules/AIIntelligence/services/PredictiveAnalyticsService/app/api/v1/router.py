"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import flows

api_router = APIRouter()

api_router.include_router(
    flows.router,
    prefix="/flows",
    tags=["flows"],
)
