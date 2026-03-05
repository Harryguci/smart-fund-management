"""ProviderSystem finance news provider (REST polling)."""

from __future__ import annotations

import asyncio
import logging
from datetime import datetime
from typing import List, Optional

import httpx

from app.schemas.news import NewsArticle
from app.services.providers.news_provider import NewsProvider

logger = logging.getLogger(__name__)


class ProviderSystemNewsProvider(NewsProvider):
    """
    ProviderSystem finance news provider.

    Expected endpoints (configurable):
    - Single ticker: GET {base_url}{ticker_path}/{ticker}?from=...&to=...&limit=...
    - Batch tickers (optional): GET {base_url}{batch_path}?tickers=AAPL,MSFT&from=...&to=...&limit=...
    - Search (optional): GET {base_url}{search_path}?q=...&from=...&to=...&limit=...
    """

    def __init__(
        self,
        *,
        base_url: str,
        api_key: str,
        timeout_seconds: int = 30,
        rate_limit_rpm: int = 60,
        max_symbols_per_request: int = 25,
        api_key_header_name: str = "X-API-Key",
        ticker_path: str = "/v1/news/by-ticker",
        batch_path: str = "/v1/news/by-tickers",
        search_path: str = "/v1/news/search",
        mode: str = "ticker",  # ticker | batch
    ):
        self.base_url = base_url.rstrip("/")
        self.api_key = api_key
        self.timeout_seconds = timeout_seconds
        self.rate_limit_rpm = max(1, rate_limit_rpm)
        self.max_symbols_per_request = max(1, max_symbols_per_request)
        self.api_key_header_name = api_key_header_name

        self.ticker_path = ticker_path
        self.batch_path = batch_path
        self.search_path = search_path
        self.mode = mode

        self._client = httpx.AsyncClient(timeout=float(timeout_seconds))
        self._rate_lock = asyncio.Lock()
        self._min_interval_seconds = 60.0 / float(self.rate_limit_rpm)
        self._last_request_at: float = 0.0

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

        try:
            cache_key = self._build_fetch_cache_key(
                kind="ticker",
                ticker=ticker,
                from_date=from_date,
                to_date=to_date,
                limit=limit,
            )
            cached = self._cache_get(cache_key)
            if cached is not None:
                return [a for a in cached if isinstance(a, NewsArticle)][:limit]

            if self.mode.lower() == "batch":
                items = await self._fetch_batch([ticker], limit, from_date, to_date)
            else:
                items = await self._fetch_ticker(ticker, limit, from_date, to_date)

            articles: List[NewsArticle] = []
            for item in items:
                article = self._parse_article(item, ticker=ticker)
                if article:
                    articles.append(article)

            self._cache_set(cache_key, articles)
            return articles[:limit]
        except Exception as e:
            logger.error("ProviderSystem get_news_by_ticker failed: %s", e, exc_info=True)
            return []

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        query = " OR ".join(keywords) if keywords else "stock market OR finance"
        try:
            cache_key = self._build_fetch_cache_key(
                kind="search",
                ticker=None,
                from_date=from_date,
                to_date=to_date,
                limit=limit,
                query=query,
            )
            cached = self._cache_get(cache_key)
            if cached is not None:
                return [a for a in cached if isinstance(a, NewsArticle)][:limit]

            items = await self._fetch_search(query, limit, from_date, to_date)
            articles: List[NewsArticle] = []
            for item in items:
                article = self._parse_article(item, ticker=None)
                if article:
                    articles.append(article)
            self._cache_set(cache_key, articles)
            return articles[:limit]
        except Exception as e:
            logger.error("ProviderSystem get_general_news failed: %s", e, exc_info=True)
            return []

    def get_provider_name(self) -> str:
        return "ProviderSystem"

    async def health_check(self) -> bool:
        try:
            # Best-effort: attempt a 1-item search query.
            _ = await self._fetch_search("test", limit=1)
            return True
        except Exception as e:
            logger.warning("ProviderSystem health check failed: %s", e)
            return False

    async def close(self) -> None:
        await self._client.aclose()

    async def _fetch_ticker(
        self,
        ticker: str,
        limit: int,
        from_date: Optional[datetime],
        to_date: Optional[datetime],
    ) -> list[dict]:
        path = self.ticker_path.rstrip("/")
        url = f"{self.base_url}{path}/{httpx.utils.quote(ticker)}"
        params = self._build_params(limit=limit, from_date=from_date, to_date=to_date)
        return await self._get_json_list(url, params=params)

    async def _fetch_batch(
        self,
        tickers: List[str],
        limit: int,
        from_date: Optional[datetime],
        to_date: Optional[datetime],
    ) -> list[dict]:
        tickers = [t.strip().upper() for t in tickers if t and t.strip()]
        if not tickers:
            return []
        tickers = tickers[: self.max_symbols_per_request]

        path = self.batch_path
        url = f"{self.base_url}{path}"
        params = self._build_params(limit=limit, from_date=from_date, to_date=to_date)
        params["tickers"] = ",".join(tickers)
        return await self._get_json_list(url, params=params)

    async def _fetch_search(
        self,
        query: str,
        limit: int,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> list[dict]:
        url = f"{self.base_url}{self.search_path}"
        params = self._build_params(limit=limit, from_date=from_date, to_date=to_date)
        params["q"] = query
        return await self._get_json_list(url, params=params)

    def _build_params(
        self,
        *,
        limit: int,
        from_date: Optional[datetime],
        to_date: Optional[datetime],
    ) -> dict:
        params: dict = {"limit": min(limit, 200)}
        if from_date is not None:
            params["from"] = from_date.replace(tzinfo=None).isoformat() + "Z"
        if to_date is not None:
            params["to"] = to_date.replace(tzinfo=None).isoformat() + "Z"
        return params

    async def _get_json_list(self, url: str, params: dict) -> list[dict]:
        await self._throttle()

        headers = {self.api_key_header_name: self.api_key} if self.api_key else {}
        # Simple retry with exponential backoff for 429/5xx.
        for attempt in range(4):
            try:
                resp = await self._client.get(url, params=params, headers=headers)
                if resp.status_code in (429, 500, 502, 503, 504):
                    raise httpx.HTTPStatusError("retryable", request=resp.request, response=resp)
                resp.raise_for_status()
                data = resp.json()

                # Accept either a raw list or {articles:[...]} style.
                if isinstance(data, list):
                    return [x for x in data if isinstance(x, dict)]
                if isinstance(data, dict):
                    for key in ("articles", "data", "results", "items"):
                        val = data.get(key)
                        if isinstance(val, list):
                            return [x for x in val if isinstance(x, dict)]
                return []
            except httpx.HTTPStatusError as e:
                status = e.response.status_code if e.response is not None else None
                if status in (429, 500, 502, 503, 504) and attempt < 3:
                    await asyncio.sleep(0.5 * (2**attempt))
                    continue
                raise

        return []

    async def _throttle(self) -> None:
        async with self._rate_lock:
            now = asyncio.get_running_loop().time()
            wait = (self._last_request_at + self._min_interval_seconds) - now
            if wait > 0:
                await asyncio.sleep(wait)
            self._last_request_at = asyncio.get_running_loop().time()

    @staticmethod
    def _parse_article(item: dict, ticker: Optional[str]) -> Optional[NewsArticle]:
        try:
            title = (item.get("title") or "").strip()
            url = item.get("url") or item.get("link")
            if not title or not url:
                return None

            published_raw = item.get("published_at") or item.get("publishedAt") or item.get("published")
            if not published_raw:
                return None

            published_at = datetime.fromisoformat(str(published_raw).replace("Z", "+00:00"))

            source = (
                item.get("source")
                or item.get("publisher")
                or (item.get("source", {}) or {}).get("name")
                or "ProviderSystem"
            )

            relevance = item.get("relevance_score") or item.get("relevanceScore")
            relevance_score = float(relevance) if relevance is not None else None

            # Prefer provider-provided ticker if present
            item_ticker = item.get("ticker")
            if not item_ticker:
                tickers = item.get("tickers")
                if isinstance(tickers, list) and tickers:
                    item_ticker = tickers[0]

            return NewsArticle(
                title=title,
                url=url,
                content=item.get("content"),
                summary=item.get("summary") or item.get("description"),
                source=str(source),
                author=item.get("author"),
                published_at=published_at,
                ticker=(str(item_ticker).upper() if item_ticker else ticker),
                relevance_score=relevance_score,
                language=item.get("language") or "en",
            )
        except Exception:
            return None

    @staticmethod
    def _build_fetch_cache_key(
        *,
        kind: str,
        ticker: Optional[str],
        from_date: Optional[datetime],
        to_date: Optional[datetime],
        limit: int,
        query: Optional[str] = None,
    ) -> str:
        def norm_dt(dt: Optional[datetime]) -> str:
            if dt is None:
                return "-"
            return dt.replace(tzinfo=None).isoformat(timespec="seconds")

        safe_query = (query or "").replace(" ", "_")[:60]
        return (
            f"news:articles:providersystem:{kind}:"
            f"{ticker or '-'}:{norm_dt(from_date)}:{norm_dt(to_date)}:{int(limit)}:{safe_query}"
        )

    @staticmethod
    def _cache_get(key: str) -> Optional[List[NewsArticle]]:
        # Provider-level cache is best-effort: if Redis isn't configured we skip.
        try:
            from app.core.config import settings
            if not settings.REDIS_URL:
                return None
            from app.utils import cache as cache_utils

            raw = cache_utils.get_json(key)
            if not raw or not isinstance(raw, list):
                return None
            articles: List[NewsArticle] = []
            for item in raw:
                if isinstance(item, dict):
                    try:
                        articles.append(NewsArticle(**item))
                    except Exception:
                        continue
            return articles
        except Exception:
            return None

    @staticmethod
    def _cache_set(key: str, articles: List[NewsArticle]) -> None:
        try:
            from app.core.config import settings
            if not settings.REDIS_URL:
                return
            from app.utils import cache as cache_utils

            cache_utils.set_json(
                key,
                [a.model_dump() for a in articles],
                ttl_seconds=min(settings.CACHE_TTL, 10 * 60),
            )
        except Exception:
            return

