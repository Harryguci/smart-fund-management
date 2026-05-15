"""Fetch system news context for ticker/news questions from NewsCrawlerService."""

from __future__ import annotations

import json
import logging
from typing import Any, Optional
from urllib.parse import quote

import httpx

from app.core.config import settings
from app.services.market_context_client import extract_candidate_symbols

logger = logging.getLogger(__name__)

_NEWS_KEYWORDS = (
    "news",
    "latest",
    "recent",
    "headline",
    "headlines",
    "tin tuc",
    "tin tức",
    "moi nhat",
    "mới nhất",
    "bai bao",
    "bài báo",
)


def should_fetch_news_context(question: str, query_context: Optional[dict[str, Any]] = None) -> bool:
    """Return True when the question looks like a ticker-news request."""
    text = (question or "").strip().lower()
    if not text:
        return False
    if any(keyword in text for keyword in _NEWS_KEYWORDS):
        return True
    return bool(extract_candidate_symbols(question, query_context))


def _format_article(article: dict[str, Any], index: int) -> str:
    published_at = article.get("published_at") or article.get("crawled_at") or "unknown"
    summary = article.get("summary") or article.get("content") or article.get("title") or ""
    if len(summary) > 500:
        summary = summary[:497] + "..."

    return "\n".join(
        [
            f"[News article {index}]",
            f"Title: {article.get('title') or 'Untitled'}",
            f"Source: {article.get('source') or 'unknown'}",
            f"Published: {published_at}",
            f"Tickers: {', '.join(article.get('tickers') or []) or 'n/a'}",
            f"URL: {article.get('url') or 'n/a'}",
            "Summary:",
            summary,
        ]
    )


async def fetch_news_context_texts(
    question: str,
    authorization: Optional[str],
    *,
    query_context: Optional[dict[str, Any]] = None,
    limit_per_symbol: int = 5,
) -> list[str]:
    """Fetch latest system news articles for symbols mentioned in the question or UI context."""
    base = (settings.NEWS_CRAWLER_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return []
    if not authorization or not authorization.lower().startswith("bearer "):
        return []
    if not should_fetch_news_context(question, query_context):
        return []

    symbols = extract_candidate_symbols(question, query_context)
    if not symbols:
        return []

    timeout = httpx.Timeout(settings.NEWS_CRAWLER_API_TIMEOUT_SECONDS)
    contexts: list[str] = []

    async with httpx.AsyncClient(timeout=timeout) as client:
        for symbol in symbols:
            url = (
                f"{base}/api/news/v1/articles/by-ticker/{quote(symbol, safe='')}"
                f"?limit={int(limit_per_symbol)}&offset=0"
            )
            try:
                resp = await client.get(
                    url,
                    headers={"Authorization": authorization, "Accept": "application/json"},
                )
                if resp.status_code >= 400:
                    logger.info("News articles unavailable for %s: http=%s", symbol, resp.status_code)
                    continue
                payload = resp.json()
            except (httpx.RequestError, json.JSONDecodeError) as exc:
                logger.warning("Failed to fetch news context for %s: %s", symbol, exc)
                continue

            items = payload.get("items") if isinstance(payload, dict) else None
            if not isinstance(items, list) or not items:
                continue

            article_blocks = [
                _format_article(article, idx)
                for idx, article in enumerate((item for item in items if isinstance(item, dict)), start=1)
            ]
            if not article_blocks:
                continue

            contexts.append(
                "\n\n".join(
                    [f"### Latest system news for {symbol}"] + article_blocks
                )
            )

    return contexts
