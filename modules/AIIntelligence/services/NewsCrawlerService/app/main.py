"""
NewsCrawlerService — FastAPI application entry point.

Lifecycle
---------
startup  → create DB tables → start APScheduler → (optional) first crawl
shutdown → stop APScheduler
"""

from __future__ import annotations

import logging
from contextlib import asynccontextmanager
from datetime import datetime

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from app.api.v1.router import api_router
from app.core.config import settings
from app.core.logging import configure_logging

configure_logging()
logger = logging.getLogger(__name__)


@asynccontextmanager
async def lifespan(app: FastAPI):
    """Application startup / shutdown lifecycle."""
    logger.info("Starting %s v%s [%s]", settings.APP_NAME, settings.APP_VERSION, settings.ENVIRONMENT)

    # ── Create DB tables ──────────────────────────────────────────────────────
    if settings.DATABASE_URL:
        try:
            from app.db.session import get_engine
            from app.db.models import CrawledArticle, CrawlJob  # ensure models are imported
            from app.db.session import Base
            async with get_engine().begin() as conn:
                await conn.run_sync(Base.metadata.create_all)
                from app.db.migrations import ensure_etl_sync_index
                await ensure_etl_sync_index(conn)
            logger.info("Database tables created / verified")
        except Exception as exc:
            logger.error("Failed to create DB tables: %s", exc, exc_info=True)
    else:
        logger.warning("DATABASE_URL not set — running in file-only mode")

    # ── Ensure file storage directory exists ──────────────────────────────────
    if settings.ENABLE_FILE_STORAGE:
        import os
        os.makedirs(settings.FILE_STORAGE_PATH, exist_ok=True)
        logger.info("File storage ready at %s", settings.FILE_STORAGE_PATH)

    # ── Start APScheduler ─────────────────────────────────────────────────────
    from app.workers.scheduler import start_scheduler
    start_scheduler()

    # ── Run first crawl immediately on startup ────────────────────────────────
    if settings.ENVIRONMENT != "test":
        import asyncio
        from app.workers.scheduler import crawl_and_persist
        logger.info("Running initial crawl on startup...")
        asyncio.create_task(crawl_and_persist(trigger="startup"))

    yield

    # ── Shutdown ──────────────────────────────────────────────────────────────
    from app.workers.scheduler import stop_scheduler
    stop_scheduler()
    logger.info("%s shutdown complete", settings.APP_NAME)


# ── FastAPI app ────────────────────────────────────────────────────────────────
app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description=(
        "NewsCrawlerService — crawls Vietnamese financial news from cafef.vn "
        "and vneconomy.vn, and exposes articles via REST API for sentiment "
        "analysis and other AI Intelligence services."
    ),
    lifespan=lifespan,
    docs_url="/docs",
    redoc_url="/redoc",
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Mount versioned API
app.include_router(api_router, prefix="/api/v1")


# ── Health check ───────────────────────────────────────────────────────────────
@app.get("/health", tags=["health"])
async def health():
    """Service health check."""
    from app.workers.scheduler import get_scheduler
    scheduler = get_scheduler()
    return {
        "status": "healthy",
        "service": settings.APP_NAME,
        "version": settings.APP_VERSION,
        "environment": settings.ENVIRONMENT,
        "scheduler_running": bool(scheduler and scheduler.running),
        "timestamp": datetime.utcnow().isoformat(),
        "config": {
            "crawl_interval_seconds": settings.CRAWL_INTERVAL_SECONDS,
            "crawl_workers": settings.CRAWL_WORKERS,
            "crawl_max_pages": settings.CRAWL_MAX_PAGES,
            "cafef": {
                "categories": list(settings.CAFEF_CATEGORIES.keys()),
                "category_count": len(settings.CAFEF_CATEGORIES),
            },
            "vneconomy": {
                "categories": list(settings.VNE_CATEGORIES.keys()),
                "category_count": len(settings.VNE_CATEGORIES),
            },
            "file_storage_enabled": settings.ENABLE_FILE_STORAGE,
            "db_connected": bool(settings.DATABASE_URL),
        },
    }


if __name__ == "__main__":
    import sys
    if "--ui" in sys.argv:
        import flet as ft
        from app.ui.dashboard import main as ui_main
        logger.info("Starting Dashboard UI...")
        ft.app(target=ui_main)
    else:
        import uvicorn
        uvicorn.run(
            "app.main:app",
            host=settings.HOST,
            port=settings.PORT,
            reload=settings.DEBUG,
            workers=1,  # APScheduler requires single worker
        )
