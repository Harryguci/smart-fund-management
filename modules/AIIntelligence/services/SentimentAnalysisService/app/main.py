import logging
from datetime import datetime, timezone
from contextlib import asynccontextmanager

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from app.api.v1.router import api_router
from app.core.config import settings
from app.db.session import Base, engine
from app.schemas.sentiment import HealthResponse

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

    # Initialize Database
    try:
        from app.db.session import init_db
        await init_db()
    except Exception as db_error:
        logger.error("Failed to initialize database: %s", db_error, exc_info=True)

    # Pre-load the configured sentiment model at startup
    try:
        from app.ml.finbert_model import get_model

        logger.info("Pre-loading sentiment model...")
        model = get_model()
        logger.info("Sentiment model loaded successfully: %s", type(model).__name__)
        app.state.model_loaded = True
    except Exception as e:
        logger.error(f"Failed to load sentiment model: {e}")
        app.state.model_loaded = False

    yield

    logger.info("Shutting down...")


# Create FastAPI application
app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="Sentiment Analysis Service for SmartFund Management System - AI Intelligence Module",
    lifespan=lifespan,
    docs_url="/docs",
    redoc_url="/redoc",
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=settings.CORS_ORIGINS,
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
    db_connected = False
    try:
        from sqlalchemy import text
        async with engine.connect() as conn:
            await conn.execute(text("SELECT 1"))
        db_connected = True
    except Exception as e:
        logger.error(f"Health check DB connection failed: {e}")

    return HealthResponse(
        status="healthy" if db_connected else "degraded",
        service=settings.APP_NAME,
        version=settings.APP_VERSION,
        model_loaded=getattr(app.state, "model_loaded", False),
        database_connected=db_connected,
        timestamp=datetime.now(timezone.utc),
    )


if __name__ == "__main__":
    import uvicorn
    import sys
    import asyncio
    import os

    # Check for migrate command or environment variable
    if len(sys.argv) > 1 and sys.argv[1] == "migrate" or os.environ.get("DB_MIGRATE") == "true":
        from app.db.session import init_db
        logger.info("Running database migrations...")
        asyncio.run(init_db())
        logger.info("Migrations completed. Exiting.")
        sys.exit(0)

    uvicorn.run(
        "app.main:app",
        host=settings.HOST,
        port=settings.PORT,
        reload=settings.DEBUG,
        workers=1 if settings.DEBUG else settings.WORKERS,
    )
