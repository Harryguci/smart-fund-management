"""Read-only session for the SmartFund ETL database."""

from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine

from app.core.config import settings

etl_engine = None
EtlSessionLocal = None

if settings.ETL_DATABASE_URL:
    _url = settings.ETL_DATABASE_URL.replace("postgresql://", "postgresql+asyncpg://")
    etl_engine = create_async_engine(_url, echo=settings.DEBUG)
    EtlSessionLocal = async_sessionmaker(
        bind=etl_engine,
        expire_on_commit=False,
        class_=AsyncSession,
    )


async def get_etl_db():
    """FastAPI dependency that yields an async ETL DB session. Raises if not configured."""
    if EtlSessionLocal is None:
        raise RuntimeError("ETL database not configured")
    async with EtlSessionLocal() as session:
        yield session
