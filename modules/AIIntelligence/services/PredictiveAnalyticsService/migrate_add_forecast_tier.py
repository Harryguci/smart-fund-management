"""Add forecast_tier column to price_forecast_results."""
import asyncio
import logging
from sqlalchemy import text

from app.db.session import feature_store_engine

logging.basicConfig(level=logging.WARNING)


async def migrate():
    conn = await feature_store_engine.connect()
    async with conn.begin():
        result = await conn.execute(
            text(
                "SELECT column_name FROM information_schema.columns "
                "WHERE table_name='price_forecast_results'"
            )
        )
        existing = {row[0] for row in result.fetchall()}
        print(f"Existing columns: {existing}")

        if "forecast_tier" not in existing:
            await conn.execute(
                text(
                    "ALTER TABLE price_forecast_results "
                    "ADD COLUMN forecast_tier VARCHAR(16)"
                )
            )
            print("Added column: forecast_tier")
            await conn.execute(
                text(
                    "UPDATE price_forecast_results SET forecast_tier = 'medium' "
                    "WHERE forecast_tier IS NULL"
                )
            )
            print("Backfilled forecast_tier=medium for existing rows")

    print("Migration completed successfully")


if __name__ == "__main__":
    asyncio.run(migrate())
