import logging
from sqlalchemy import MetaData, text
from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine
from sqlalchemy.orm import DeclarativeBase

from app.core.config import settings

logger = logging.getLogger(__name__)

NAMING_CONVENTION = {
    "ix": "ix_%(column_0_label)s",
    "uq": "uq_%(table_name)s_%(column_0_name)s",
    "ck": "ck_%(table_name)s_%(constraint_name)s",
    "fk": "fk_%(table_name)s_%(column_0_name)s_%(referred_table_name)s",
    "pk": "pk_%(table_name)s",
}


metadata = MetaData(naming_convention=NAMING_CONVENTION)


class Base(DeclarativeBase):
    """Base class for all ORM models."""

    metadata = metadata


db_url = settings.DATABASE_URL
if db_url.startswith("postgresql://"):
    db_url = db_url.replace("postgresql://", "postgresql+asyncpg://", 1)

engine = create_async_engine(
    db_url,
    echo=settings.DEBUG,
)

AsyncSessionLocal = async_sessionmaker(
    bind=engine,
    expire_on_commit=False,
    class_=AsyncSession,
)

# Feature Store (SmartFund_ETL) engine
feature_store_engine = create_async_engine(
    settings.FEATURE_STORE_DATABASE_URL,
    echo=settings.DEBUG,
)

FeatureStoreSessionLocal = async_sessionmaker(
    bind=feature_store_engine,
    expire_on_commit=False,
    class_=AsyncSession,
)

async def get_db() -> AsyncSession:
    """FastAPI dependency that yields an async DB session."""
    async with AsyncSessionLocal() as session:
        yield session

async def get_feature_store_db() -> AsyncSession:
    """Yield a session to the SmartFund_ETL database."""
    async with FeatureStoreSessionLocal() as session:
        yield session

# News Crawler (SmartFund_News) engine
news_crawler_engine = create_async_engine(
    settings.NEWS_CRAWLER_DATABASE_URL,
    echo=settings.DEBUG,
)

NewsCrawlerSessionLocal = async_sessionmaker(
    bind=news_crawler_engine,
    expire_on_commit=False,
    class_=AsyncSession,
)

async def get_news_crawler_db() -> AsyncSession:
    """Yield a session to the SmartFund_News database."""
    async with NewsCrawlerSessionLocal() as session:
        yield session

async def init_db():
    """
    Initialize the database:
    1. Ensure the database itself exists
    2. Create all tables defined in models
    """
    from app.db.database import ensure_database_exists
    
    # Run database existence check (synchronous)
    ensure_database_exists()
    
    # Import models to ensure they are registered with Base.metadata
    from app.models.analysis_job import AnalysisJob
    from app.models.sentiment_result import SentimentResult
    from app.models.sentiment_aggregate import SentimentAggregate
    from app.models.ticker_feature import TickerFeature
    
    try:
        async with engine.begin() as conn:
            await conn.run_sync(Base.metadata.create_all)
        logger.info("Database initialized successfully (tables created or already exist)")
    except Exception as e:
        logger.error(f"Failed to initialize database tables: {e}")
        raise

