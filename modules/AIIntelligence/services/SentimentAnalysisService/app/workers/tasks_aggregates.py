"""Celery tasks for building sentiment aggregates."""

from __future__ import annotations

import asyncio
from datetime import datetime, timedelta
from typing import List, Optional

from celery import shared_task
from sqlalchemy import Select, distinct, select

from app.db.session import AsyncSessionLocal
from app.models.sentiment_result import SentimentResult
from app.services.analytics_service import AnalyticsService


def _floor_to_hour(ts: datetime) -> datetime:
    return ts.replace(minute=0, second=0, microsecond=0)


def _floor_to_day(ts: datetime) -> datetime:
    return ts.replace(hour=0, minute=0, second=0, microsecond=0)


async def _list_known_tickers(session) -> List[str]:
    stmt: Select = (
        select(distinct(SentimentResult.ticker))
        .where(SentimentResult.source_type == "ticker", SentimentResult.ticker.is_not(None))
    )
    rows = (await session.execute(stmt)).scalars().all()
    return [t for t in rows if t]


async def _build_for_range(period_type: str, from_ts: datetime, to_ts: datetime) -> int:
    async with AsyncSessionLocal() as session:
        service = AnalyticsService(session=session)
        tickers = await _list_known_tickers(session)

        created = 0
        for ticker in tickers:
            cursor = from_ts
            while cursor < to_ts:
                if period_type == "hourly":
                    window_start = cursor
                    window_end = cursor + timedelta(hours=1)
                    cursor = window_end
                elif period_type == "daily":
                    window_start = cursor
                    window_end = cursor + timedelta(days=1)
                    cursor = window_end
                else:
                    raise ValueError(f"Unsupported period_type: {period_type}")

                agg = await service.aggregate_ticker_window(
                    ticker=ticker,
                    period_type=period_type,
                    window_start=window_start,
                    window_end=window_end,
                )
                if agg is not None:
                    created += 1
        return created


@shared_task(name="aggregates.build_recent")
def build_recent_aggregates(period_type: str = "hourly") -> int:
    """Build aggregates for the most recent period window."""
    now = datetime.utcnow()
    if period_type == "hourly":
        end_ts = _floor_to_hour(now)
        start_ts = end_ts - timedelta(hours=2)  # reprocess last 2 hours for safety
    elif period_type == "daily":
        end_ts = _floor_to_day(now)
        start_ts = end_ts - timedelta(days=2)
    else:
        raise ValueError(f"Unsupported period_type: {period_type}")

    return asyncio.run(_build_for_range(period_type=period_type, from_ts=start_ts, to_ts=end_ts))


@shared_task(name="aggregates.backfill_ticker")
def backfill_ticker_aggregates(ticker: str, period_type: str = "daily", days: int = 30) -> int:
    """Backfill aggregates for a single ticker for N days.

    For Phase 1 we compute windows and upsert aggregates. This job can be used
    after deploying the `sentiment_aggregates` schema to warm up history.
    """
    import asyncio

    async def _run() -> int:
        now = datetime.utcnow()
        if period_type == "hourly":
            end_ts = _floor_to_hour(now)
            start_ts = end_ts - timedelta(hours=days * 24)
        elif period_type == "daily":
            end_ts = _floor_to_day(now)
            start_ts = end_ts - timedelta(days=days)
        else:
            raise ValueError(f"Unsupported period_type: {period_type}")

        async with AsyncSessionLocal() as session:
            service = AnalyticsService(session=session)
            created = 0
            cursor = start_ts
            while cursor < end_ts:
                if period_type == "hourly":
                    window_start = cursor
                    window_end = cursor + timedelta(hours=1)
                    cursor = window_end
                else:
                    window_start = cursor
                    window_end = cursor + timedelta(days=1)
                    cursor = window_end

                agg = await service.aggregate_ticker_window(
                    ticker=ticker,
                    period_type=period_type,
                    window_start=window_start,
                    window_end=window_end,
                )
                if agg is not None:
                    created += 1
            return created

    return asyncio.run(_run())

