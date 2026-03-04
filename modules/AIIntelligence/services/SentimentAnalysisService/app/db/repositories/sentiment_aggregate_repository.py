"""Repository for sentiment aggregate time-series."""

from __future__ import annotations

from datetime import datetime
from typing import List, Optional

from sqlalchemy import Select, select
from sqlalchemy.dialects.postgresql import insert
from sqlalchemy.ext.asyncio import AsyncSession

from app.models.sentiment_aggregate import SentimentAggregate


class SentimentAggregateRepository:
    """Data access layer for sentiment aggregates."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def upsert_aggregate(
        self,
        *,
        ticker: str,
        period_type: str,
        period_start: datetime,
        period_end: datetime,
        sentiment: str,
        confidence: float,
        bullish_score: float,
        bearish_score: float,
        neutral_score: float,
        article_count: int,
    ) -> SentimentAggregate:
        stmt = insert(SentimentAggregate).values(
            ticker=ticker.upper(),
            period_type=period_type,
            period_start=period_start,
            period_end=period_end,
            sentiment=sentiment,
            confidence=confidence,
            bullish_score=bullish_score,
            bearish_score=bearish_score,
            neutral_score=neutral_score,
            article_count=article_count,
        )

        stmt = stmt.on_conflict_do_update(
            index_elements=["ticker", "period_type", "period_start"],
            set_=dict(
                period_end=period_end,
                sentiment=sentiment,
                confidence=confidence,
                bullish_score=bullish_score,
                bearish_score=bearish_score,
                neutral_score=neutral_score,
                article_count=article_count,
            ),
        ).returning(SentimentAggregate)

        row = (await self._session.execute(stmt)).scalar_one()
        await self._session.commit()
        return row

    async def get_aggregates_for_ticker(
        self,
        *,
        ticker: str,
        period_type: str,
        from_ts: datetime,
        to_ts: datetime,
        limit: int = 2000,
    ) -> List[SentimentAggregate]:
        stmt: Select = (
            select(SentimentAggregate)
            .where(
                SentimentAggregate.ticker == ticker.upper(),
                SentimentAggregate.period_type == period_type,
                SentimentAggregate.period_start >= from_ts,
                SentimentAggregate.period_start <= to_ts,
            )
            .order_by(SentimentAggregate.period_start.asc())
            .limit(limit)
        )
        return (await self._session.execute(stmt)).scalars().all()

