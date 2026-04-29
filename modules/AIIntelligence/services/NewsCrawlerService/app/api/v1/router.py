"""API v1 router — aggregates all endpoint routers."""

from fastapi import APIRouter
from app.api.v1.articles import router as articles_router
from app.api.v1.crawl_jobs import router as crawl_jobs_router

api_router = APIRouter()
api_router.include_router(articles_router)
api_router.include_router(crawl_jobs_router)
