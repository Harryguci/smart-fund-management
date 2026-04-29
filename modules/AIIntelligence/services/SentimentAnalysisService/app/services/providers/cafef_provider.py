"""
CafeFProvider — NewsProvider implementation backed by NewsCrawlerService.

Instead of scraping cafef.vn directly, this provider queries the
NewsCrawlerService REST API, keeping scraping and sentiment analysis
cleanly separated.
"""

from __future__ import annotations

import logging
from datetime import datetime
from typing import List, Optional

import httpx

from app.schemas.news import NewsArticle
from app.services.providers.news_provider import NewsProvider

logger = logging.getLogger(__name__)

# Default page size for REST API queries
_DEFAULT_LIMIT = 50


class CafeFProvider(NewsProvider):
    """
    NewsProvider that reads crawled cafef.vn articles
    from the NewsCrawlerService REST API.

    Configuration (via SentimentAnalysisService settings):
        CAFEF_CRAWLER_BASE_URL : base URL of NewsCrawlerService, e.g. http://localhost:8007
        CAFEF_CRAWLER_TIMEOUT_SECONDS : request timeout (default: 30)
    """

    def __init__(self, base_url: str, timeout_seconds: int = 30) -> None:
        self._base_url = base_url.rstrip("/")
        self._timeout = timeout_seconds
        self._client: Optional[httpx.AsyncClient] = None

    def _get_client(self) -> httpx.AsyncClient:
        if self._client is None or self._client.is_closed:
            self._client = httpx.AsyncClient(
                base_url=self._base_url,
                timeout=self._timeout,
            )
        return self._client

    # ── NewsProvider interface ─────────────────────────────────────────────────

    def get_provider_name(self) -> str:
        return "CafeF"

    async def health_check(self) -> bool:
        """Ping the NewsCrawlerService health endpoint."""
        try:
            resp = await self._get_client().get("/health")
            return resp.status_code == 200
        except Exception as exc:
            logger.warning("CafeFProvider health check failed: %s", exc)
            return False

    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = _DEFAULT_LIMIT,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """
        Query NewsCrawlerService for articles mentioning the given ticker.

        GET /api/v1/articles/by-ticker/{ticker}?from=...&to=...&limit=...
        """
        params = {"limit": limit}
        if from_date:
            params["from_date"] = from_date.isoformat()
        if to_date:
            params["to_date"] = to_date.isoformat()

        try:
            resp = await self._get_client().get(
                f"/api/v1/articles/by-ticker/{ticker.upper()}",
                params=params,
            )
            resp.raise_for_status()
            data = resp.json()
            items = data.get("items", [])
        except httpx.HTTPError as exc:
            logger.error("CafeFProvider ticker=%s error: %s", ticker, exc)
            return []

        return [self._to_news_article(item) for item in items]

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = _DEFAULT_LIMIT,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """
        Query NewsCrawlerService for general financial news,
        optionally filtered by keywords.

        GET /api/v1/articles?keyword=...&from=...&to=...&limit=...
        """
        params: dict = {"limit": limit}
        if keywords:
            params["keyword"] = " ".join(keywords)
        if from_date:
            params["from_date"] = from_date.isoformat()
        if to_date:
            params["to_date"] = to_date.isoformat()

        try:
            resp = await self._get_client().get("/api/v1/articles", params=params)
            resp.raise_for_status()
            data = resp.json()
            items = data.get("items", [])
        except httpx.HTTPError as exc:
            logger.error("CafeFProvider general news error: %s", exc)
            return []

        return [self._to_news_article(item) for item in items]

    # ── Private helpers ────────────────────────────────────────────────────────

    @staticmethod
    def _to_news_article(item: dict) -> NewsArticle:
        """Map a NewsCrawlerService article dict to a NewsArticle schema."""
        published_raw = item.get("published_at")
        published_at = datetime.fromisoformat(published_raw) if published_raw else None

        return NewsArticle(
            title=item.get("title", ""),
            url=item.get("url", ""),
            summary=item.get("summary"),
            content=item.get("content"),
            source=item.get("source", "cafef"),
            published_at=published_at,
            tickers=item.get("tickers", []),
        )

    async def aclose(self) -> None:
        """Close the underlying HTTP client."""
        if self._client and not self._client.is_closed:
            await self._client.aclose()
