"""Celery tasks for background sentiment analysis."""

from __future__ import annotations

import asyncio
from typing import List

from celery import shared_task

from app.db.repositories.sentiment_repository import SentimentRepository
from app.db.session import AsyncSessionLocal
from app.ml.finbert_model import get_model
from app.services.sentiment_service import SentimentService


async def _analyze_and_persist_ticker(ticker: str, window_hours: int = 24, limit: int = 50) -> None:
    """Async helper to analyze a ticker and persist a snapshot result."""
    async with AsyncSessionLocal() as session:
        service = SentimentService(finbert_model=get_model())
        repo = SentimentRepository(session=session)

        result = await service.analyze_ticker(
            ticker=ticker,
            lookback_hours=window_hours,
            limit=limit,
        )

        await repo.add_ticker_result(
            ticker=result.ticker,
            sentiment=result.sentiment,
            bullish_score=result.bullish_score,
            bearish_score=result.bearish_score,
            neutral_score=result.neutral_score,
            article_count=result.article_count,
            provider=result.provider_used,
            created_at=result.to_timestamp,
        )


@shared_task(name="sentiment.analyze_ticker_background")
def analyze_ticker_background(ticker: str, window_hours: int = 24, limit: int = 50) -> None:
    """Background task to analyze a single ticker and update persistence/cache."""
    asyncio.run(_analyze_and_persist_ticker(ticker=ticker, window_hours=window_hours, limit=limit))


@shared_task(name="sentiment.analyze_tickers_batch")
def analyze_tickers_batch(tickers: List[str], window_hours: int = 24, limit: int = 50) -> None:
    """Background task to analyze a batch of tickers."""
    for ticker in tickers:
        analyze_ticker_background.delay(ticker=ticker, window_hours=window_hours, limit=limit)

