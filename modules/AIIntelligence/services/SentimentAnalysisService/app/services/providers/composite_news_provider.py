"""Chain multiple news providers (ETL DB first, then gateway news API)."""

from __future__ import annotations

import logging
from datetime import datetime
from typing import List, Optional, Sequence

from app.schemas.news import NewsArticle
from app.services.providers.news_provider import NewsProvider

logger = logging.getLogger(__name__)


class CompositeNewsProvider(NewsProvider):
    """Try providers in order until articles are returned."""

    def __init__(self, providers: Sequence[NewsProvider]):
        if not providers:
            raise ValueError("CompositeNewsProvider requires at least one provider")
        self._providers = list(providers)

    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        for provider in self._providers:
            try:
                articles = await provider.get_news_by_ticker(
                    ticker=ticker,
                    limit=limit,
                    from_date=from_date,
                    to_date=to_date,
                )
            except Exception as exc:
                logger.warning(
                    "Provider %s failed for %s: %s",
                    provider.get_provider_name(),
                    ticker,
                    exc,
                )
                continue
            if articles:
                logger.info(
                    "News for %s from %s (%s articles)",
                    ticker,
                    provider.get_provider_name(),
                    len(articles),
                )
                return articles
        return []

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        for provider in self._providers:
            if not hasattr(provider, "get_general_news"):
                continue
            try:
                articles = await provider.get_general_news(
                    keywords=keywords,
                    limit=limit,
                    from_date=from_date,
                    to_date=to_date,
                )
            except Exception as exc:
                logger.warning(
                    "Provider %s general news failed: %s",
                    provider.get_provider_name(),
                    exc,
                )
                continue
            if articles:
                return articles
        return []

    def get_provider_name(self) -> str:
        names = [p.get_provider_name() for p in self._providers]
        return "+".join(names)

    async def health_check(self) -> bool:
        for provider in self._providers:
            if await provider.health_check():
                return True
        return False
