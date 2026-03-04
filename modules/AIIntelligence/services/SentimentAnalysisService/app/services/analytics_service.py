"""Analytics service for building sentiment time-series aggregates."""

from __future__ import annotations

from datetime import datetime
from typing import Iterable, Optional

from sqlalchemy import Select, func, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.repositories.sentiment_aggregate_repository import SentimentAggregateRepository
from app.models.sentiment_result import SentimentResult


class AnalyticsService:
    """Service for computing sentiment aggregates from raw sentiment results."""

    def __init__(self, session: AsyncSession):
        self._session = session
        self._aggregate_repo = SentimentAggregateRepository(session=session)

    async def aggregate_ticker_window(
        self,
        *,
        ticker: str,
        period_type: str,
        window_start: datetime,
        window_end: datetime,
    ):
        """
        Compute an aggregate for a ticker over a given time window and upsert it.

        Aggregation semantics:
        - Mean of class scores across snapshots in the window
        - sentiment = argmax(mean scores)
        - confidence = max(mean scores)
        - article_count = sum(article_count) across snapshots (nulls treated as 0)
        """
        stmt: Select = (
            select(
                func.avg(SentimentResult.bullish_score).label("bullish_avg"),
                func.avg(SentimentResult.bearish_score).label("bearish_avg"),
                func.avg(SentimentResult.neutral_score).label("neutral_avg"),
                func.sum(func.coalesce(SentimentResult.article_count, 0)).label("article_sum"),
            )
            .where(
                SentimentResult.ticker == ticker.upper(),
                SentimentResult.source_type == "ticker",
                SentimentResult.created_at >= window_start,
                SentimentResult.created_at < window_end,
            )
        )

        row = (await self._session.execute(stmt)).mappings().one()

        if row["bullish_avg"] is None:
            # No data in window
            return None

        bullish = float(row["bullish_avg"])
        bearish = float(row["bearish_avg"])
        neutral = float(row["neutral_avg"])
        article_count = int(row["article_sum"] or 0)

        scores = {"bullish": bullish, "bearish": bearish, "neutral": neutral}
        sentiment = max(scores, key=scores.get)
        confidence = float(scores[sentiment])

        return await self._aggregate_repo.upsert_aggregate(
            ticker=ticker,
            period_type=period_type,
            period_start=window_start,
            period_end=window_end,
            sentiment=sentiment,
            confidence=confidence,
            bullish_score=bullish,
            bearish_score=bearish,
            neutral_score=neutral,
            article_count=article_count,
        )

