# app/api/v1/router.py

from fastapi import APIRouter
from app.api.v1.endpoints import sentiment

api_router = APIRouter()

api_router.include_router(
    sentiment.router,
    prefix="/sentiment",
    tags=["sentiment"]
)