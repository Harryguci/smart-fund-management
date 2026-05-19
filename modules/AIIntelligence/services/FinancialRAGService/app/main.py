"""FinancialRAGService FastAPI application."""

import logging
import time
import asyncio
from contextlib import asynccontextmanager
from datetime import datetime
from pathlib import Path
from uuid import uuid4

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from app.api.v1.endpoints import internal
from app.api.v1.router import api_router
from app.core.config import settings

logging.basicConfig(
    level=settings.LOG_LEVEL,
    format="%(asctime)s - %(name)s - %(levelname)s - %(message)s",
)
logger = logging.getLogger(__name__)
_ai_startup_ready = False


async def _warm_ai_clients() -> bool:
    """Warm provider clients and wait for self-hosted embeddings to accept requests."""
    from app.services.embedding_service import get_embeddings
    from app.services.llm_service import get_llm

    logger.info(
        "Pre-warming AI clients (llm_provider=%s embedding_provider=%s)...",
        settings.LLM_PROVIDER,
        settings.EMBEDDING_PROVIDER,
    )

    emb = get_embeddings()
    llm = get_llm()

    from app.services.embedding_service import validate_embedding_dimension

    if settings.EMBEDDING_PROVIDER == "self_hosted":
        deadline = time.monotonic() + max(0.0, settings.AI_STARTUP_MAX_WAIT_SECONDS)
        attempt = 0
        last_error: str | None = None

        while time.monotonic() <= deadline:
            attempt += 1
            ok, err = await validate_embedding_dimension()
            if ok:
                logger.info(
                    "Self-hosted embedding backend ready after %d attempt(s); dim=%d",
                    attempt,
                    settings.EMBEDDING_DIMENSION,
                )
                logger.info("AI clients ready: embeddings=%s llm=%s", emb is not None, llm is not None)
                return True
            last_error = err
            logger.info(
                "Waiting for self-hosted embedding backend (attempt=%d): %s",
                attempt,
                err,
            )
            await asyncio.sleep(max(0.5, settings.AI_STARTUP_POLL_SECONDS))

        logger.warning(
            "Self-hosted embedding backend did not become ready within %.1f seconds: %s",
            settings.AI_STARTUP_MAX_WAIT_SECONDS,
            last_error,
        )
        return False

    ok, err = await validate_embedding_dimension()
    if not ok:
        logger.warning("Embedding dimension validation failed: %s", err)
        return False

    logger.info("AI clients ready: embeddings=%s llm=%s", emb is not None, llm is not None)
    return emb is not None and llm is not None


@asynccontextmanager
async def lifespan(app: FastAPI):
    """Manage application lifecycle."""
    global _ai_startup_ready
    logger.info("Starting %s v%s", settings.APP_NAME, settings.APP_VERSION)

    if settings.DATABASE_URL:
        try:
            # Prefer migration-driven schema management for predictable rollouts.
            from alembic import command
            from alembic.config import Config

            alembic_ini = Path(__file__).resolve().parents[1] / "alembic.ini"
            config = Config(str(alembic_ini))
            # script_location in alembic.ini is relative; make it absolute
            script_abs = alembic_ini.parent / config.get_main_option("script_location")
            config.set_main_option("script_location", str(script_abs))
            # prepend_sys_path is relative to the ini file; make it absolute too
            psp = config.get_main_option("prepend_sys_path", ".")
            config.set_main_option("prepend_sys_path", str(alembic_ini.parent / psp))
            # Use the actual DATABASE_URL from settings
            config.set_main_option("sqlalchemy.url", settings.DATABASE_URL)
            command.upgrade(config, "head")
            logger.info("Database migrations applied")
        except Exception as e:
            logger.error("Failed to apply database migrations: %s", e, exc_info=True)
            raise
    else:
        logger.warning("DATABASE_URL not set; document storage disabled")

    # Pre-warm provider-backed AI clients.
    try:
        _ai_startup_ready = await _warm_ai_clients()
    except Exception as e:
        logger.warning("Failed to pre-warm AI clients: %s", e)
        _ai_startup_ready = False

    yield

    logger.info("Shutting down...")


app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="Financial RAG Service for SmartFund with provider-based LLM/embedding integrations",
    lifespan=lifespan,
    docs_url="/docs",
    redoc_url="/redoc",
)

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


@app.middleware("http")
async def request_trace_middleware(request, call_next):
    request_id = request.headers.get("x-request-id", str(uuid4()))
    start = time.perf_counter()
    response = await call_next(request)
    latency_ms = (time.perf_counter() - start) * 1000
    response.headers["x-request-id"] = request_id
    response.headers["x-response-time-ms"] = f"{latency_ms:.2f}"
    logger.info(
        "request_id=%s method=%s path=%s status=%s latency_ms=%.2f",
        request_id,
        request.method,
        request.url.path,
        response.status_code,
        latency_ms,
    )
    return response

app.include_router(api_router, prefix="/api/v1")
app.include_router(internal.router, prefix="/internal/v1")


@app.get("/health", tags=["health"])
async def health_check():
    """Health check for gateway and probes."""
    return {
        "status": "healthy",
        "service": settings.APP_NAME,
        "version": settings.APP_VERSION,
        "llm_provider": settings.LLM_PROVIDER,
        "embedding_provider": settings.EMBEDDING_PROVIDER,
        "ai_provider_connected": _ai_startup_ready,
        "timestamp": datetime.utcnow().isoformat() + "Z",
    }


@app.get("/health/ready", tags=["health"])
async def readiness_check():
    """Readiness probe - checks if the service can handle requests."""
    issues = []

    # Check database
    if settings.DATABASE_URL:
        try:
            from app.db.session import is_database_configured

            if not is_database_configured():
                issues.append("database:not_configured")
        except Exception:
            issues.append("database:error")

    # Check provider-specific AI config
    issues.extend(settings.validate_embedding_provider_config())
    issues.extend(settings.validate_llm_provider_config())
    issues.extend(settings.validate_web_search_provider_config())
    if not _ai_startup_ready:
        issues.append("ai.startup:not_ready")

    healthy = len(issues) == 0
    return {
        "status": "healthy" if healthy else "unhealthy",
        "issues": issues,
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
