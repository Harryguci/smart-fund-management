"""News crawler articles via the public API gateway (no API key)."""

from __future__ import annotations

import logging
from datetime import datetime
from typing import List, Optional

import httpx

from app.core.config import settings
from app.schemas.news import NewsArticle
from app.services.providers.news_provider import NewsProvider

logger = logging.getLogger(__name__)


class GatewayNewsProvider(NewsProvider):
    """Fetch articles from NewsCrawler through the SFMS API gateway."""

    def __init__(
        self,
        *,
        base_url: Optional[str] = None,
        timeout_seconds: int = 30,
    ):
        self.base_url = (base_url or settings.GATEWAY_NEWS_API_BASE_URL).rstrip("/")
        self.timeout_seconds = timeout_seconds
        self._client = httpx.AsyncClient(timeout=float(timeout_seconds))

    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        ticker = (ticker or "").strip().upper()
        if not ticker:
            return []

        # News crawler returns newest first; avoid tight from_date windows that hide recent crawls.
        params: dict = {"ticker": ticker, "limit": str(min(limit, 200))}

        url = f"{self.base_url}/articles"
        try:
            resp = await self._client.get(url, params=params)
            resp.raise_for_status()
            data = resp.json()
        except Exception as exc:
            logger.warning("Gateway news fetch failed for %s: %s", ticker, exc)
            return []

        items = data.get("items") if isinstance(data, dict) else None
        if not isinstance(items, list):
            return []

        articles: List[NewsArticle] = []
        for item in items:
            if not isinstance(item, dict):
                continue
            parsed = self._parse_article(item, ticker)
            if parsed is not None:
                articles.append(parsed)
        return articles[:limit]

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        if keywords:
            return await self.get_news_by_ticker(
                ticker=keywords[0],
                limit=limit,
                from_date=from_date,
                to_date=to_date,
            )
        params: dict = {"limit": str(min(limit, 200))}
        if from_date is not None:
            params["from_date"] = from_date.replace(tzinfo=None).isoformat() + "Z"
        if to_date is not None:
            params["to_date"] = to_date.replace(tzinfo=None).isoformat() + "Z"
        try:
            resp = await self._client.get(f"{self.base_url}/articles", params=params)
            resp.raise_for_status()
            data = resp.json()
        except Exception as exc:
            logger.warning("Gateway general news fetch failed: %s", exc)
            return []
        items = data.get("items") if isinstance(data, dict) else None
        if not isinstance(items, list):
            return []
        articles: List[NewsArticle] = []
        for item in items:
            if isinstance(item, dict):
                parsed = self._parse_article(item, "MARKET")
                if parsed:
                    articles.append(parsed)
        return articles[:limit]

    def get_provider_name(self) -> str:
        return "GatewayNews"

    async def health_check(self) -> bool:
        try:
            resp = await self._client.get(
                f"{self.base_url}/articles",
                params={"limit": "1"},
            )
            return resp.status_code == 200
        except Exception:
            return False

    async def close(self) -> None:
        await self._client.aclose()

    @staticmethod
    def _parse_article(item: dict, ticker: str) -> Optional[NewsArticle]:
        title = (item.get("title") or "").strip()
        url = item.get("url")
        if not title or not url:
            return None

        published_raw = (
            item.get("published_at")
            or item.get("crawled_at")
            or item.get("publishedAt")
        )
        if published_raw:
            published_at = datetime.fromisoformat(str(published_raw).replace("Z", "+00:00"))
        else:
            published_at = datetime.utcnow()

        tickers = item.get("tickers")
        item_ticker = ticker
        if isinstance(tickers, list) and tickers:
            item_ticker = str(tickers[0]).upper()

        source = item.get("source") or "news_crawler"
        return NewsArticle(
            title=title,
            url=url,
            content=item.get("content"),
            summary=item.get("summary"),
            source=str(source),
            author=item.get("author"),
            published_at=published_at,
            ticker=item_ticker,
            language=item.get("language") or "vi",
        )
