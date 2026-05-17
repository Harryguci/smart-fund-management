import logging
from datetime import datetime
from contextlib import asynccontextmanager
from typing import Optional

from fastapi import FastAPI, Depends
from fastapi.middleware.cors import CORSMiddleware

from app.api.dependencies import get_ensemble_forecaster
from app.api.v1.router import api_router
from app.core.config import settings
from app.db.session import Base, engine, get_db, get_etl_db
from app.db import models as _models  # noqa: F401
from app.schemas.forecast import HealthResponse

# Configure logging
logging.basicConfig(
    level=settings.LOG_LEVEL,
    format="%(asctime)s - %(name)s - %(levelname)s - %(message)s",
)
logger = logging.getLogger(__name__)


@asynccontextmanager
async def lifespan(app: FastAPI):
    """Manage application lifecycle (startup and shutdown events)."""
    logger.info(f"Starting {settings.APP_NAME} v{settings.APP_VERSION}")
    logger.info(f"Environment: {settings.ENVIRONMENT}")

    # Create database tables for all models on startup
    try:
        async with engine.begin() as conn:
            await conn.run_sync(Base.metadata.create_all)
        logger.info("Database tables created or already exist")
    except Exception as db_error:
        logger.error("Failed to create database tables: %s", db_error, exc_info=True)

    # Pre-load ML models at startup
    try:
        logger.info("Initializing ensemble forecaster...")
        forecaster = get_ensemble_forecaster()
        app.state.models_loaded = True
        logger.info("Ensemble forecaster initialized successfully")
    except Exception as e:
        logger.error(f"Failed to initialize ensemble forecaster: {e}", exc_info=True)
        app.state.models_loaded = False

    yield

    logger.info("Shutting down...")
    # Cleanup ensemble forecaster if needed
    forecaster = get_ensemble_forecaster()
    if forecaster:
        try:
            forecaster.cleanup()
        except Exception as e:
            logger.warning(f"Error cleaning up ensemble forecaster: {e}")


# Create FastAPI application
app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="AI-powered Price Forecasting Service for SmartFund Management System - AI Intelligence Module",
    lifespan=lifespan,
    docs_url="/docs",
    redoc_url="/redoc",
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=[
        "http://152.42.254.211:3000",
        "https://152.42.254.211:3000",
        "http://localhost:3000",
        "https://localhost:3000",
        "http://localhost:3001",
        "https://localhost:3001",
    ],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Include API router
app.include_router(api_router, prefix="/api/v1")


@app.get("/health", response_model=HealthResponse, tags=["health"])
async def health_check():
    """
    Health check endpoint.

    Returns:
        HealthResponse with service status
    """
    return HealthResponse(
        status="healthy",
        service=settings.APP_NAME,
        version=settings.APP_VERSION,
        models_loaded=getattr(app.state, "models_loaded", False),
        timestamp=datetime.utcnow(),
    )


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(
        "app.main:app",
        host=settings.HOST,
        port=settings.PORT,
        reload=settings.DEBUG,
        workers=1 if settings.DEBUG else settings.WORKERS,
    )
