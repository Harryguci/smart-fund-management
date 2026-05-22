#!/usr/bin/env python3
"""Quick check: PredictiveAnalytics feature store + DeepSeek from running container."""
import asyncio
import os
import sys

import httpx
from sqlalchemy import text
from sqlalchemy.ext.asyncio import create_async_engine


async def main() -> int:
    db_url = os.environ.get(
        "FEATURE_STORE_DATABASE_URL",
        "postgresql+asyncpg://sfms:changeme_postgres@157.245.48.34:5432/SmartFund_ETL",
    )
    if db_url.startswith("postgresql://"):
        db_url = db_url.replace("postgresql://", "postgresql+asyncpg://", 1)

    engine = create_async_engine(db_url, echo=False)
    async with engine.connect() as conn:
        tf = (await conn.execute(text("SELECT COUNT(*) FROM ticker_features"))).scalar()
        ar = (await conn.execute(text("SELECT COUNT(*) FROM analysis_reports"))).scalar()
        sample = (
            await conn.execute(
                text(
                    "SELECT ticker, date, rsi_14 FROM ticker_features "
                    "WHERE ticker IN ('FPT','VNM','VNINDEX') ORDER BY date DESC LIMIT 5"
                )
            )
        ).fetchall()
        print(f"ticker_features rows: {tf}")
        print(f"analysis_reports rows: {ar}")
        print("sample features:", sample)

    api_key = os.environ.get("DEEPSEEK_API_KEY", "")
    base = os.environ.get("DEEPSEEK_BASE_URL", "https://api.deepseek.com/v1").rstrip("/")
    model = os.environ.get("LLM_MODEL", "deepseek-chat")
    if api_key:
        async with httpx.AsyncClient(timeout=20.0) as client:
            r = await client.post(
                f"{base}/chat/completions",
                headers={
                    "Authorization": f"Bearer {api_key}",
                    "Content-Type": "application/json",
                },
                json={
                    "model": model,
                    "messages": [{"role": "user", "content": "Say OK"}],
                    "max_tokens": 8,
                },
            )
            print(f"DeepSeek {model}: HTTP {r.status_code}")
            print(r.text[:300])
    else:
        print("DEEPSEEK_API_KEY not set — skip LLM probe")

    await engine.dispose()
    return 0


if __name__ == "__main__":
    sys.exit(asyncio.run(main()))
