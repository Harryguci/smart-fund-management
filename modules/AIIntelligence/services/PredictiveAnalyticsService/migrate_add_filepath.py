"""Add missing columns to analysis_reports table."""
import asyncio
import sys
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
                "WHERE table_name='analysis_reports'"
            )
        )
        existing = {row[0] for row in result.fetchall()}
        print(f"Existing columns: {existing}")

        if "file_path" not in existing:
            await conn.execute(
                text("ALTER TABLE analysis_reports ADD COLUMN file_path VARCHAR")
            )
            print("Added column: file_path")

        if "status" not in existing:
            await conn.execute(
                text(
                    "ALTER TABLE analysis_reports "
                    "ADD COLUMN status VARCHAR NOT NULL DEFAULT 'completed'"
                )
            )
            print("Added column: status")

        if "error_message" not in existing:
            await conn.execute(
                text("ALTER TABLE analysis_reports ADD COLUMN error_message VARCHAR")
            )
            print("Added column: error_message")

    print("Migration completed successfully")


if __name__ == "__main__":
    asyncio.run(migrate())