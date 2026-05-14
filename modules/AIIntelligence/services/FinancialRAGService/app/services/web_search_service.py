"""Web search provider abstraction for fresh external finance context."""

from __future__ import annotations

import asyncio
import html
import json
import logging
import re
from dataclasses import dataclass
from html.parser import HTMLParser
from typing import Any
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urljoin
from urllib.request import Request, urlopen

from app.core.config import settings

logger = logging.getLogger(__name__)


@dataclass(slots=True)
class WebSearchResult:
    title: str
    link: str
    snippet: str
    display_link: str | None = None
    published_at: str | None = None


class _DuckDuckGoResultParser(HTMLParser):
    def __init__(self, base_url: str):
        super().__init__()
        self.base_url = base_url
        self.results: list[dict[str, str]] = []
        self._current: dict[str, str] | None = None
        self._capture_title = False
        self._capture_snippet = False
        self._title_buffer: list[str] = []
        self._snippet_buffer: list[str] = []

    def handle_starttag(self, tag: str, attrs):
        attr = dict(attrs)
        if tag == "a" and "result__a" in (attr.get("class") or ""):
            href = attr.get("href", "")
            self._current = {
                "link": urljoin(self.base_url, href),
                "display_link": attr.get("data-testid", "") or "",
            }
            self._capture_title = True
            self._title_buffer = []
        elif self._current is not None and tag in {"a", "span"}:
            klass = attr.get("class") or ""
            if "result__snippet" in klass or "result-snippet" in klass:
                self._capture_snippet = True
                self._snippet_buffer = []

    def handle_endtag(self, tag: str):
        if self._current is not None and tag == "a" and self._capture_title:
            self._capture_title = False
            title = html.unescape("".join(self._title_buffer).strip())
            if title:
                self._current["title"] = title
        elif self._current is not None and tag in {"a", "span"} and self._capture_snippet:
            self._capture_snippet = False
            snippet = html.unescape("".join(self._snippet_buffer).strip())
            if snippet:
                self._current["snippet"] = snippet
                self.results.append(self._current)
                self._current = None

    def handle_data(self, data: str):
        if self._capture_title:
            self._title_buffer.append(data)
        elif self._capture_snippet:
            self._snippet_buffer.append(data)


class DuckDuckGoSearchClient:
    """Free search provider using DuckDuckGo HTML results."""

    def __init__(
        self,
        *,
        base_url: str | None = None,
        timeout_seconds: float = 10.0,
    ) -> None:
        self._base_url = base_url or settings.DUCKDUCKGO_BASE_URL
        self._timeout_seconds = timeout_seconds

    async def search(
        self,
        query: str,
        *,
        max_results: int | None = None,
        freshness: str | None = None,
    ) -> list[WebSearchResult]:
        return await asyncio.to_thread(
            self._search_sync,
            query,
            max_results or settings.WEB_SEARCH_MAX_RESULTS,
            freshness or settings.WEB_SEARCH_DATE_RESTRICT,
        )

    def _search_sync(
        self,
        query: str,
        max_results: int,
        freshness: str | None,
    ) -> list[WebSearchResult]:
        params: dict[str, Any] = {
            "q": query,
            "kl": "us-en",
            "kp": _duckduckgo_safe_search(settings.DUCKDUCKGO_SAFESEARCH),
        }
        duckduckgo_freshness = _normalize_duckduckgo_freshness(freshness)
        if duckduckgo_freshness:
            params["df"] = duckduckgo_freshness

        url = f"{self._base_url}?{urlencode(params)}"
        request = Request(url, headers={"User-Agent": "SmartFund-FinancialRAGService/1.0"})

        try:
            with urlopen(request, timeout=self._timeout_seconds) as response:
                payload = response.read().decode("utf-8", errors="ignore")
        except (HTTPError, URLError, TimeoutError, OSError, ValueError) as exc:
            logger.warning("DuckDuckGo web search failed: %s", exc)
            return []

        parser = _DuckDuckGoResultParser(self._base_url)
        parser.feed(payload)

        results: list[WebSearchResult] = []
        for item in parser.results[:max_results]:
            title = item.get("title", "").strip()
            link = item.get("link", "").strip()
            snippet = item.get("snippet", "").strip()
            if not title or not link or not snippet:
                continue
            results.append(
                WebSearchResult(
                    title=title,
                    link=link,
                    snippet=snippet,
                    display_link=item.get("display_link") or _display_domain(link),
                    published_at=None,
                )
            )
        return results


class BraveSearchClient:
    """Paid Brave Search API client."""

    def __init__(
        self,
        *,
        api_key: str,
        base_url: str | None = None,
        timeout_seconds: float = 10.0,
    ) -> None:
        self._api_key = api_key
        self._base_url = base_url or settings.BRAVE_SEARCH_BASE_URL
        self._timeout_seconds = timeout_seconds

    async def search(
        self,
        query: str,
        *,
        max_results: int | None = None,
        freshness: str | None = None,
    ) -> list[WebSearchResult]:
        return await asyncio.to_thread(
            self._search_sync,
            query,
            max_results or settings.WEB_SEARCH_MAX_RESULTS,
            freshness or settings.WEB_SEARCH_DATE_RESTRICT,
        )

    def _search_sync(
        self,
        query: str,
        max_results: int,
        freshness: str | None,
    ) -> list[WebSearchResult]:
        params: dict[str, Any] = {
            "q": query,
            "count": max(1, min(max_results, 20)),
            "country": settings.BRAVE_SEARCH_COUNTRY,
            "search_lang": settings.BRAVE_SEARCH_LANGUAGE,
            "ui_lang": settings.BRAVE_UI_LANGUAGE,
            "safesearch": settings.BRAVE_SAFESEARCH,
            "text_decorations": "false",
            "spellcheck": "true",
        }
        if freshness:
            params["freshness"] = freshness
        if settings.BRAVE_INCLUDE_EXTRA_SNIPPETS:
            params["extra_snippets"] = "true"
        if settings.BRAVE_RESULT_FILTERS:
            params["result_filter"] = [
                value.strip() for value in settings.BRAVE_RESULT_FILTERS.split(",") if value.strip()
            ]

        url = f"{self._base_url}?{urlencode(params, doseq=True)}"
        request = Request(
            url,
            headers={
                "Accept": "application/json",
                "Accept-Encoding": "gzip",
                "X-Subscription-Token": self._api_key,
            },
        )

        try:
            with urlopen(request, timeout=self._timeout_seconds) as response:
                payload = json.loads(response.read().decode("utf-8"))
        except (HTTPError, URLError, TimeoutError, OSError, ValueError) as exc:
            logger.warning("Brave web search failed: %s", exc)
            return []

        return _parse_brave_payload(payload, max_results)


def _duckduckgo_safe_search(mode: str) -> str:
    normalized = (mode or "").strip().lower()
    if normalized in {"strict", "off", "moderate"}:
        return {"off": "-2", "moderate": "1", "strict": "2"}[normalized]
    return "1"


def _normalize_duckduckgo_freshness(freshness: str | None) -> str | None:
    if not freshness:
        return None
    normalized = freshness.strip().lower()
    if normalized in {"pd", "d1", "day"}:
        return "d"
    if normalized in {"pw", "d7", "week"}:
        return "w"
    if normalized in {"pm", "d30", "month"}:
        return "m"
    if normalized in {"py", "d365", "year"}:
        return "y"
    return None


def _display_domain(link: str) -> str:
    match = re.match(r"^https?://([^/]+)", link)
    return match.group(1) if match else link


def _parse_brave_payload(payload: dict[str, Any], max_results: int) -> list[WebSearchResult]:
    results: list[WebSearchResult] = []

    def add_result(item: dict[str, Any]) -> None:
        title = str(item.get("title") or "").strip()
        link = str(item.get("url") or item.get("link") or "").strip()
        snippet = str(item.get("description") or item.get("snippet") or "").strip()
        if not title or not link or not snippet:
            return
        results.append(
            WebSearchResult(
                title=title,
                link=link,
                snippet=snippet,
                display_link=_extract_display_link(item, link),
                published_at=_extract_published_at(item),
            )
        )

    web_section = payload.get("web")
    if isinstance(web_section, dict):
        for item in web_section.get("results") or []:
            if len(results) >= max_results:
                break
            if isinstance(item, dict):
                add_result(item)

        if len(results) < max_results:
            for item in web_section.get("mixed") or []:
                if len(results) >= max_results:
                    break
                if isinstance(item, dict):
                    add_result(item)

    if len(results) < max_results and isinstance(payload.get("results"), list):
        for item in payload["results"]:
            if len(results) >= max_results:
                break
            if isinstance(item, dict):
                add_result(item)

    return results[:max_results]


def _extract_display_link(item: dict[str, Any], fallback: str) -> str | None:
    for key in ("display_url", "displayUrl", "source"):
        value = item.get(key)
        if isinstance(value, str) and value:
            return value
    return fallback


def _extract_published_at(item: dict[str, Any]) -> str | None:
    for key in ("age", "published", "publishedAt", "date"):
        value = item.get(key)
        if isinstance(value, str) and value:
            return value
    return None


_web_search_client: object | None = None
_web_search_client_cache_key: tuple[Any, ...] | None = None


def get_web_search_client():
    """Return a cached search client based on WEB_SEARCH_PROVIDER."""
    global _web_search_client, _web_search_client_cache_key
    cache_key = (
        settings.WEB_SEARCH_PROVIDER,
        settings.BRAVE_API_KEY,
        settings.BRAVE_SEARCH_BASE_URL,
        settings.BRAVE_SEARCH_COUNTRY,
        settings.BRAVE_SEARCH_LANGUAGE,
        settings.BRAVE_UI_LANGUAGE,
        settings.BRAVE_SAFESEARCH,
        settings.BRAVE_INCLUDE_EXTRA_SNIPPETS,
        settings.BRAVE_RESULT_FILTERS,
        settings.DUCKDUCKGO_BASE_URL,
        settings.DUCKDUCKGO_SAFESEARCH,
        float(settings.WEB_SEARCH_TIMEOUT_SECONDS),
    )
    if _web_search_client is None or _web_search_client_cache_key != cache_key:
        if settings.WEB_SEARCH_PROVIDER == "brave":
            _web_search_client = BraveSearchClient(
                api_key=settings.BRAVE_API_KEY,
                base_url=settings.BRAVE_SEARCH_BASE_URL,
                timeout_seconds=settings.WEB_SEARCH_TIMEOUT_SECONDS,
            )
        elif settings.WEB_SEARCH_PROVIDER == "duckduckgo":
            _web_search_client = DuckDuckGoSearchClient(
                base_url=settings.DUCKDUCKGO_BASE_URL,
                timeout_seconds=settings.WEB_SEARCH_TIMEOUT_SECONDS,
            )
        else:
            _web_search_client = None
        _web_search_client_cache_key = cache_key
    return _web_search_client
