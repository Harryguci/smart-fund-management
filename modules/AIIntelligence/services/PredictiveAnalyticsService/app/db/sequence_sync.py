"""Keep PostgreSQL id sequences aligned after manual imports or restores."""

import logging

from sqlalchemy import text

from app.db.session import feature_store_engine

logger = logging.getLogger(__name__)

_SEQUENCE_TABLES = (
    "price_forecast_results",
    "analysis_reports",
    "analysis_scheduler_settings",
    "forecast_model_records",
)


async def sync_postgres_id_sequences() -> None:
    """Bump each serial sequence to MAX(id) so inserts do not collide."""
    async with feature_store_engine.begin() as conn:
        for table in _SEQUENCE_TABLES:
            seq_result = await conn.execute(
                text("SELECT pg_get_serial_sequence(:table_name, 'id')"),
                {"table_name": table},
            )
            sequence_name = seq_result.scalar()
            if not sequence_name:
                continue

            max_result = await conn.execute(
                text(f"SELECT COALESCE(MAX(id), 0) FROM {table}")  # noqa: S608 — table from allowlist
            )
            max_id = int(max_result.scalar() or 0)
            if max_id < 1:
                await conn.execute(
                    text("SELECT setval(CAST(:seq AS regclass), 1, false)"),
                    {"seq": sequence_name},
                )
            else:
                await conn.execute(
                    text("SELECT setval(CAST(:seq AS regclass), :max_id, true)"),
                    {"seq": sequence_name, "max_id": max_id},
                )
            logger.info("Synced sequence %s for %s (max_id=%s)", sequence_name, table, max_id)
