"""Celery tasks for cache warming and related background work."""

from __future__ import annotations

from typing import List

from celery import shared_task

from app.core.config import settings
from app.workers.tasks_sentiment import analyze_ticker_background


def _default_hot_tickers() -> List[str]:
    """Return a default list of hot tickers for cache warming.

    In a later phase this can be replaced by a configuration table or
    integration with portfolio holdings.
    """
    return ["AAPL", "MSFT", "GOOGL", "TSLA", "AMZN"]


@shared_task(name="cache.warm_ticker_cache")
def warm_ticker_cache(window_hours: int = 24, limit: int = 50) -> None:
    """Pre-warm ticker sentiment cache for a set of important tickers."""
    tickers = _default_hot_tickers()
    for ticker in tickers:
        analyze_ticker_background.delay(ticker=ticker, window_hours=window_hours, limit=limit)

