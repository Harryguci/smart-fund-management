import logging
import psycopg2
from urllib.parse import urlparse
from app.core.config import settings

logger = logging.getLogger(__name__)

def ensure_database_exists():
    """
    Check if the database in DATABASE_URL exists, and create it if it doesn't.
    Connects to the default 'postgres' database to perform the check and creation.
    """
    if not settings.DATABASE_URL:
        logger.warning("DATABASE_URL is not set, skipping database existence check")
        return

    # Parse the DATABASE_URL
    # Format: postgresql+asyncpg://user:pass@host:port/dbname
    url = settings.DATABASE_URL
    if "+asyncpg" in url:
        url = url.replace("+asyncpg", "")
    
    parsed = urlparse(url)
    db_name = parsed.path.lstrip("/")
    
    # Connection parameters for the 'postgres' maintenance database
    db_params = {
        "user": parsed.username,
        "password": parsed.password,
        "host": parsed.hostname,
        "port": parsed.port or 5432,
        "dbname": "postgres"
    }

    conn = None
    try:
        # Connect to 'postgres' database
        conn = psycopg2.connect(**db_params)
        conn.autocommit = True
        with conn.cursor() as cur:
            # Check if target database exists
            cur.execute(f"SELECT 1 FROM pg_catalog.pg_database WHERE datname = '{db_name}'")
            exists = cur.fetchone()
            if not exists:
                logger.info(f"Database '{db_name}' does not exist. Creating...")
                cur.execute(f"CREATE DATABASE {db_name}")
                logger.info(f"Database '{db_name}' created successfully")
            else:
                logger.debug(f"Database '{db_name}' already exists")
    except Exception as e:
        logger.error(f"Error ensuring database exists: {e}")
        # We don't raise here to allow the main app to attempt connection and fail normally if needed
    finally:
        if conn:
            conn.close()
