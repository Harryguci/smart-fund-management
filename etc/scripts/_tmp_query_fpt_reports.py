#!/usr/bin/env python3
import asyncio
from sqlalchemy import text
from app.db.session import feature_store_engine

async def main():
    async with feature_store_engine.connect() as conn:
        r = await conn.execute(
            text(
                """
                SELECT id, symbol, generated_at, status,
                       substring(content from 1 for 100) AS preview,
                       file_path, error_message
                FROM analysis_reports
                WHERE symbol = 'FPT'
                ORDER BY generated_at DESC
                LIMIT 8
                """
            )
        )
        for row in r:
            print(dict(row._mapping))

asyncio.run(main())
