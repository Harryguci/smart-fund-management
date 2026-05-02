"""Database session and base model setup."""

from sqlalchemy import MetaData
from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine
from sqlalchemy.orm import DeclarativeBase

from app.core.config import settings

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


engine = create_async_engine(
    settings.DATABASE_URL.replace("postgresql://", "postgresql+asyncpg://"),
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

