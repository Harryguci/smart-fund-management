from sqlalchemy.ext.asyncio import AsyncSession, create_async_engine, async_sessionmaker
from sqlalchemy.orm import DeclarativeBase
from app.core.config import settings

def get_async_database_url(url: str):
    """Convert DATABASE_URL to use async driver if needed."""
    if not url:
        return ""
    if "+asyncpg" in url:
        return url
    if url.startswith("postgresql://"):
        return url.replace("postgresql://", "postgresql+asyncpg://", 1)
    if url.startswith("postgres://"):
        return url.replace("postgres://", "postgresql+asyncpg://", 1)
    return url

# Feature Store Engine and Session
feature_store_engine = create_async_engine(
    get_async_database_url(settings.FEATURE_STORE_DATABASE_URL or ""),
    echo=settings.DEBUG,
)

feature_store_session_maker = async_sessionmaker(
    feature_store_engine,
    class_=AsyncSession,
    expire_on_commit=False,
)

class Base(DeclarativeBase):
    """Base class for all database models."""
    pass

async def get_feature_store_db():
    """Dependency for getting async Feature Store database session."""
    async with feature_store_session_maker() as session:
        try:
            yield session
        finally:
            await session.close()

async def init_db():
    """Initialize database tables."""
    from app.db.models import TickerFeature, PriceForecastResult, ForecastModelRecord
    from app.db.sequence_sync import sync_postgres_id_sequences

    async with feature_store_engine.begin() as conn:
        # Create tables if they don't exist
        await conn.run_sync(Base.metadata.create_all)
    await sync_postgres_id_sequences()
