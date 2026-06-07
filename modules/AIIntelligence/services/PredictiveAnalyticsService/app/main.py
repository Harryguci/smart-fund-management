"""PredictiveAnalyticsService FastAPI application."""

import logging
import asyncio
from datetime import datetime, timezone

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from contextlib import asynccontextmanager
from app.api.v1.router import api_router
from app.core.config import settings
from app.integrations.redis_client import redis_client
from app.db.session import init_db
from app.services.background_tasks import run_scheduled_forecasts
from app.services.analysis_background import run_scheduled_analysis_reports
from app.services.scheduler import ForecastTrainingScheduler
from app.core.forecast_config import TRAINING as train_cfg

logging.basicConfig(
    level=settings.LOG_LEVEL,
    format="%(asctime)s - %(name)s - %(levelname)s - %(message)s",
)
logger = logging.getLogger(__name__)

@asynccontextmanager
async def lifespan(app: FastAPI):
    """Manage application lifecycle."""
    logger.info("Starting PredictiveAnalyticsService...")
    
    # Initialize Database
    try:
        await init_db()
        logger.info("Database tables initialized successfully.")
    except Exception as e:
        logger.error(f"Failed to initialize database: {e}")
        # Depending on criticality, you might want to raise e here
    
    # Initialize Redis
    await redis_client.connect()

    forecast_task = None
    analysis_task = None
    if settings.ANALYSIS_SCHEDULE_ENABLED:
        # Background jobs are expensive and should be disabled in local debug sessions.
        forecast_task = asyncio.create_task(run_scheduled_forecasts())
        analysis_task = asyncio.create_task(run_scheduled_analysis_reports())
    else:
        logger.info("Scheduled forecast/analysis tasks are disabled by ANALYSIS_SCHEDULE_ENABLED=false")
    
    yield
    
    # Cleanup
    if forecast_task is not None:
        forecast_task.cancel()
        try:
            await forecast_task
        except asyncio.CancelledError:
            pass

    if analysis_task is not None:
        analysis_task.cancel()
        try:
            await analysis_task
        except asyncio.CancelledError:
            pass
        
    await redis_client.disconnect()
    logger.info("Shutting down PredictiveAnalyticsService...")

app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="Predictive Analytics Service for SmartFund - flows and price forecasting",
    docs_url="/docs",
    redoc_url="/redoc",
    lifespan=lifespan,
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=settings.CORS_ORIGINS,
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(api_router, prefix="/api/v1")


@app.get("/health", tags=["health"])
async def health_check():
    """Health check for gateway and probes."""
    # Check Database
    db_ok = False
    try:
        from sqlalchemy import text
        from app.db.session import feature_store_engine
        async with feature_store_engine.connect() as conn:
            await conn.execute(text("SELECT 1"))
        db_ok = True
    except Exception as e:
        logger.error(f"Health check DB failed: {e}")

    # Check Redis
    redis_ok = False
    try:
        redis_ok = await redis_client.ping()
    except Exception as e:
        logger.error(f"Health check Redis failed: {e}")

    return {
        "status": "healthy" if db_ok and redis_ok else "degraded",
        "service": settings.APP_NAME,
        "version": settings.APP_VERSION,
        "database": "connected" if db_ok else "disconnected",
        "redis": "connected" if redis_ok else "disconnected",
        "timestamp": datetime.now(timezone.utc).isoformat(),
    }


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(
        "app.main:app",
        host=settings.HOST,
        port=settings.PORT,
        reload=settings.DEBUG,
        workers=1 if settings.DEBUG else settings.WORKERS,
    )
