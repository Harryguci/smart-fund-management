from sqlalchemy.ext.asyncio import AsyncSession, create_async_engine, async_sessionmaker
from sqlalchemy.orm import DeclarativeBase
import os

from app.core.config import settings


def get_async_database_url(url: str):
    """Convert DATABASE_URL to use async driver if needed."""
    
    # If URL already has async driver, return as-is
    if "+asyncpg" in url or "+aiosqlite" in url:
        return url
    
    # Convert postgresql:// to postgresql+asyncpg://
    if url.startswith("postgresql://"):
        return url.replace("postgresql://", "postgresql+asyncpg://", 1)
    
    # Convert postgres:// to postgresql+asyncpg://
    if url.startswith("postgres://"):
        return url.replace("postgres://", "postgresql+asyncpg://", 1)
    
    # Convert sqlite:// to sqlite+aiosqlite://
    if url.startswith("sqlite://"):
        return url.replace("sqlite://", "sqlite+aiosqlite://", 1)
    
    return url


# Create async engine with asyncpg driver
engine = create_async_engine(
    get_async_database_url(settings.DATABASE_URL),
    pool_size=settings.DATABASE_POOL_SIZE,
    max_overflow=settings.DATABASE_MAX_OVERFLOW,
    echo=settings.DEBUG,
)

# Create async session factory
async_session_maker = async_sessionmaker(
    engine,
    class_=AsyncSession,
    expire_on_commit=False,
)

# ETL Database Engine and Session
etl_engine = create_async_engine(
    get_async_database_url(settings.ETL_DATABASE_URL),
    pool_size=settings.DATABASE_POOL_SIZE,
    max_overflow=settings.DATABASE_MAX_OVERFLOW,
    echo=settings.DEBUG,
)

etl_session_maker = async_sessionmaker(
    etl_engine,
    class_=AsyncSession,
    expire_on_commit=False,
)


class Base(DeclarativeBase):
    """Base class for all database models."""
    pass


async def get_db():
    """Dependency for getting async database session."""
    async with async_session_maker() as session:
        try:
            yield session
        finally:
            await session.close()


async def get_etl_db():
    """Dependency for getting async ETL database session."""
    async with etl_session_maker() as session:
        try:
            yield session
        finally:
            await session.close()