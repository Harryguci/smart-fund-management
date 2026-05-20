"""Lightweight idempotent DB migrations for existing deployments."""

from __future__ import annotations

import logging

from sqlalchemy import text
from sqlalchemy.ext.asyncio import AsyncConnection

logger = logging.getLogger(__name__)


async def ensure_etl_sync_index(conn: AsyncConnection) -> None:
    """Create composite index for ETL keyset pagination on (crawled_at, id)."""
    await conn.execute(
        text(
            "CREATE INDEX IF NOT EXISTS ix_crawled_articles_crawled_at_id "
            "ON crawled_articles (crawled_at ASC, id ASC)"
        )
    )
    logger.info("Verified index ix_crawled_articles_crawled_at_id on crawled_articles")
