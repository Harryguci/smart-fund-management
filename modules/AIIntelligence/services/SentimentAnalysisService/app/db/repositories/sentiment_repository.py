"""Repository for working with sentiment results."""

from datetime import datetime
from typing import List, Optional

from sqlalchemy import Select, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.models.sentiment_result import SentimentResult
from app.schemas.sentiment import TickerHistoryPoint


class SentimentRepository:
    """Data access layer for sentiment results."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def add_ticker_result(
        self,
        *,
        ticker: str,
        sentiment: str,
        bullish_score: float,
        bearish_score: float,
        neutral_score: float,
        article_count: int,
        provider: str,
        created_at: Optional[datetime] = None,
    ) -> SentimentResult:
        """Persist a new ticker sentiment result."""
        instance = SentimentResult(
            ticker=ticker.upper(),
            text_hash=None,
            sentiment=sentiment,
            bullish_score=bullish_score,
            bearish_score=bearish_score,
            neutral_score=neutral_score,
            article_count=article_count,
            source_type="ticker",
            provider=provider,
            created_at=created_at or datetime.utcnow(),
        )
        self._session.add(instance)
        await self._session.commit()
        await self._session.refresh(instance)
        return instance

    async def get_ticker_history(
        self,
        *,
        ticker: str,
        from_ts: datetime,
        to_ts: datetime,
        limit: int = 500,
    ) -> List[TickerHistoryPoint]:
        """Fetch basic ticker sentiment history between two timestamps."""
        stmt: Select = (
            select(SentimentResult)
            .where(
                SentimentResult.ticker == ticker.upper(),
                SentimentResult.source_type == "ticker",
                SentimentResult.created_at >= from_ts,
                SentimentResult.created_at <= to_ts,
            )
            .order_by(SentimentResult.created_at.asc())
            .limit(limit)
        )

        rows = (await self._session.execute(stmt)).scalars().all()

        return [
            TickerHistoryPoint(
                timestamp=row.created_at,
                sentiment=row.sentiment,
                bullish_score=row.bullish_score,
                bearish_score=row.bearish_score,
                neutral_score=row.neutral_score,
                article_count=row.article_count or 0,
            )
            for row in rows
        ]

