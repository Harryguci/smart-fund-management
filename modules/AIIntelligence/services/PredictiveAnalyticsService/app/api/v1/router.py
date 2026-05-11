"""API v1 router configuration."""

from fastapi import APIRouter

from app.api.v1.endpoints import flows, price, analysis, training

api_router = APIRouter()

api_router.include_router(
    flows.router,
    prefix="/flows",
    tags=["flows"],
)

api_router.include_router(
    price.router,
    prefix="/price",
    tags=["price"],
)

api_router.include_router(
    analysis.router,
    prefix="/analysis",
    tags=["analysis"],
)

api_router.include_router(
    training.router,
    prefix="/training",
    tags=["training"],
)
