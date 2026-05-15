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


engine = None
AsyncSessionLocal = None
_configured_database_url = None


def get_async_session_local():
    """Return an async session factory for the configured DB, initializing lazily."""
    global engine, AsyncSessionLocal, _configured_database_url

    database_url = settings.DATABASE_URL
    if not database_url:
        AsyncSessionLocal = None
        engine = None
        _configured_database_url = None
        return None

    if AsyncSessionLocal is not None and _configured_database_url == database_url:
        return AsyncSessionLocal

    _url = database_url.replace("postgresql://", "postgresql+asyncpg://")
    engine = create_async_engine(_url, echo=settings.DEBUG)
    AsyncSessionLocal = async_sessionmaker(
        bind=engine,
        expire_on_commit=False,
        class_=AsyncSession,
    )
    _configured_database_url = database_url
    return AsyncSessionLocal


def is_database_configured() -> bool:
    """Return True when a DB URL exists and a session factory can be created."""
    return get_async_session_local() is not None


async def get_db():
    """FastAPI dependency that yields an async DB session. Raises if DB not configured."""
    session_factory = get_async_session_local()
    if session_factory is None:
        raise RuntimeError("Database not configured")
    async with session_factory() as session:
        yield session
