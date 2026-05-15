"""Read-only session for the SmartFund ETL database."""

from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine

from app.core.config import settings

etl_engine = None
EtlSessionLocal = None
_configured_etl_database_url = None


def get_etl_session_local():
    """Return an async session factory for the configured ETL DB, initializing lazily."""
    global etl_engine, EtlSessionLocal, _configured_etl_database_url

    database_url = settings.ETL_DATABASE_URL
    if not database_url:
        etl_engine = None
        EtlSessionLocal = None
        _configured_etl_database_url = None
        return None

    if EtlSessionLocal is not None and _configured_etl_database_url == database_url:
        return EtlSessionLocal

    _url = database_url.replace("postgresql://", "postgresql+asyncpg://")
    etl_engine = create_async_engine(_url, echo=settings.DEBUG)
    EtlSessionLocal = async_sessionmaker(
        bind=etl_engine,
        expire_on_commit=False,
        class_=AsyncSession,
    )
    _configured_etl_database_url = database_url
    return EtlSessionLocal


async def get_etl_db():
    """FastAPI dependency that yields an async ETL DB session. Raises if not configured."""
    session_factory = get_etl_session_local()
    if session_factory is None:
        raise RuntimeError("ETL database not configured")
    async with session_factory() as session:
        yield session
