"""PredictiveAnalyticsService FastAPI application."""

import logging
import asyncio
from datetime import datetime

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from contextlib import asynccontextmanager
from app.api.v1.router import api_router
from app.core.config import settings
from app.integrations.redis_client import redis_client
from app.db.session import init_db
from app.services.background_tasks import run_scheduled_forecasts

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
    
    # Start background forecast task
    forecast_task = asyncio.create_task(run_scheduled_forecasts())
    
    yield
    
    # Cleanup
    forecast_task.cancel()
    try:
        await forecast_task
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
    allow_origins=["http://localhost:3000"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(api_router, prefix="/api/v1")


@app.get("/health", tags=["health"])
async def health_check():
    """Health check for gateway and probes."""
    return {
        "status": "healthy",
        "service": settings.APP_NAME,
        "version": settings.APP_VERSION,
        "timestamp": datetime.utcnow().isoformat() + "Z",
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
