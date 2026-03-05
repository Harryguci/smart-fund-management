"""Celery tasks for sentiment shift detection."""

from __future__ import annotations

import asyncio
import logging
from datetime import datetime, timedelta, timezone
from typing import List, Optional, Tuple

from celery import shared_task
from sqlalchemy import distinct, select

from app.db.repositories.sentiment_aggregate_repository import SentimentAggregateRepository
from app.db.session import AsyncSessionLocal
from app.integrations.rabbitmq import publish_sentiment_shift
from app.models.sentiment_aggregate import SentimentAggregate

logger = logging.getLogger(__name__)

# Minimum change in dominant score to consider a shift (e.g. 0.3 = 30%)
SHIFT_THRESHOLD = 0.3


def _floor_to_hour(ts: datetime) -> datetime:
    return ts.replace(minute=0, second=0, microsecond=0)


async def _list_tickers_with_aggregates(session) -> List[str]:
    """Return distinct tickers that have hourly sentiment aggregates."""
    stmt = (
        select(distinct(SentimentAggregate.ticker))
        .where(SentimentAggregate.period_type == "hourly")
    )
    rows = (await session.execute(stmt)).scalars().all()
    return [t for t in rows if t]


def _avg_scores(aggregates: List[SentimentAggregate]) -> Optional[Tuple[float, float, float]]:
    """Average bullish, bearish, neutral scores; return (bullish, bearish, neutral) or None if empty."""
    if not aggregates:
        return None
    n = len(aggregates)
    b = sum(a.bullish_score for a in aggregates) / n
    r = sum(a.bearish_score for a in aggregates) / n
    u = sum(a.neutral_score for a in aggregates) / n
    return (b, r, u)


def _dominant_sentiment(bullish: float, bearish: float, neutral: float) -> str:
    d = {"bullish": bullish, "bearish": bearish, "neutral": neutral}
    return max(d, key=d.get)


def _severity_from_magnitude(magnitude: float) -> str:
    if magnitude >= 0.5:
        return "high"
    if magnitude >= 0.35:
        return "medium"
    return "low"


async def _detect_and_publish_shifts() -> int:
    """
    Load recent vs baseline aggregates per ticker; detect shifts; publish to RabbitMQ.
    Current window: last 1 hour. Baseline: previous 24 hours.
    """
    now = datetime.now(timezone.utc)
    current_end = _floor_to_hour(now)
    current_start = current_end - timedelta(hours=1)
    baseline_end = current_start
    baseline_start = baseline_end - timedelta(hours=24)

    count = 0
    async with AsyncSessionLocal() as session:
        repo = SentimentAggregateRepository(session)
        tickers = await _list_tickers_with_aggregates(session)
        for ticker in tickers:
            try:
                baseline_aggs = await repo.get_aggregates_for_ticker(
                    ticker=ticker,
                    period_type="hourly",
                    from_ts=baseline_start,
                    to_ts=baseline_end,
                )
                current_aggs = await repo.get_aggregates_for_ticker(
                    ticker=ticker,
                    period_type="hourly",
                    from_ts=current_start,
                    to_ts=current_end,
                )
                baseline_scores = _avg_scores(baseline_aggs)
                current_scores = _avg_scores(current_aggs)
                if baseline_scores is None or current_scores is None:
                    continue
                b_bull, b_bear, b_neut = baseline_scores
                c_bull, c_bear, c_neut = current_scores
                prev_sentiment = _dominant_sentiment(b_bull, b_bear, b_neut)
                curr_sentiment = _dominant_sentiment(c_bull, c_bear, c_neut)

                # Magnitude: max absolute change in any score
                magnitude = max(
                    abs(c_bull - b_bull),
                    abs(c_bear - b_bear),
                    abs(c_neut - b_neut),
                )
                if magnitude < SHIFT_THRESHOLD:
                    continue

                # shift_type: direction of move (e.g. more bearish -> "bearish")
                if c_bear > b_bear and (c_bear - b_bear) >= (c_bull - b_bull):
                    shift_type = "bearish"
                elif c_bull > b_bull and (c_bull - b_bull) >= (c_bear - b_bear):
                    shift_type = "bullish"
                else:
                    shift_type = "neutral"
                severity = _severity_from_magnitude(magnitude)

                await publish_sentiment_shift(
                    ticker=ticker,
                    shift_type=shift_type,
                    magnitude=round(magnitude, 3),
                    current_sentiment=curr_sentiment,
                    previous_sentiment=prev_sentiment,
                    severity=severity,
                    detected_at=now,
                )
                count += 1
            except Exception as e:
                logger.warning("Shift detection failed for ticker %s: %s", ticker, e)
    return count


@shared_task(name="alerts.detect_sentiment_shifts")
def detect_sentiment_shifts() -> int:
    """
    Detect significant sentiment shifts from recent vs baseline aggregates and
    publish sentiment.shift_detected events to RabbitMQ.

    Uses hourly aggregates: current = last 1 hour, baseline = previous 24 hours.
    When RabbitMQ is unavailable, errors are logged and the task still returns
    the number of shifts detected.
    """
    try:
        return asyncio.run(_detect_and_publish_shifts())
    except Exception as e:
        logger.exception("detect_sentiment_shifts failed: %s", e)
        return 0
