"""Celery tasks for news collection."""

from __future__ import annotations

from typing import Dict, List

from celery import shared_task

from app.services.providers.provider_factory import get_news_provider


@shared_task(name="news.collect_for_ticker")
def collect_news_for_ticker(ticker: str, limit: int = 50) -> int:
    """Collect latest news for a single ticker.

    For Phase 1 this task only fetches articles via the provider and returns
    the number of articles fetched. Persistence to a dedicated news table
    can be added in the historical-data phase.
    """
    # This task is synchronous; providers expose async APIs, so we use a
    # simple event loop run for now.
    import asyncio

    async def _run() -> int:
        provider = get_news_provider()
        articles = await provider.get_news_by_ticker(ticker=ticker, limit=limit)
        return len(articles)

    return asyncio.run(_run())


@shared_task(name="news.collect_for_tickers_batch")
def collect_news_for_tickers_batch(tickers: List[str], limit: int = 50) -> Dict[str, int]:
    """Collect news for a batch of tickers."""
    results: Dict[str, int] = {}
    for t in tickers:
        results[t] = collect_news_for_ticker(t, limit=limit)
    return results

