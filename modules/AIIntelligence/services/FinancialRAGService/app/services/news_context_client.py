"""Fetch system news context for ticker/news questions from NewsCrawlerService."""

from __future__ import annotations

import json
import logging
import re
import unicodedata
from typing import Any, Optional
from urllib.parse import quote, urlparse

import httpx

from app.core.config import settings
from app.services.instrument_resolver import resolve_instrument_symbols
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

_ENTITY_ALIASES: dict[str, tuple[str, ...]] = {
    "gold": ("gold", "vang", "gia vang", "xauusd"),
    "bitcoin": ("bitcoin", "btc", "crypto"),
    "ethereum": ("ethereum", "eth"),
    "federal-reserve": ("fed", "federal reserve", "fomc"),
    "ecb": ("ecb", "european central bank"),
    "sbv": ("sbv", "ngan hang nha nuoc", "state bank of vietnam"),
    "opec": ("opec", "opec+"),
    "middle-east": ("middle east", "trung dong"),
    "strait-of-hormuz": ("strait of hormuz", "hormuz"),
    "iran": ("iran",),
    "russia": ("russia", "nga"),
    "ukraine": ("ukraine",),
    "china": ("china", "trung quoc"),
}

_THEME_KEYWORDS: dict[str, tuple[str, ...]] = {
    "monetary-policy": ("lai suat", "rate cut", "rate hike", "interest rate", "tariff"),
    "inflation": ("inflation", "lam phat", "cpi"),
    "geopolitical-instability": ("war", "conflict", "attack", "ceasefire", "sanction", "cang thang"),
    "earnings": ("earnings", "ket qua kinh doanh", "loi nhuan"),
    "major-corporate-event": ("merger", "acquisition", "bankruptcy", "ipo", "investigation"),
    "energy-market": ("oil", "crude", "gia dau", "xang dau"),
    "safe-haven-flow": ("safe haven", "tru an", "flight to safety"),
}


def _normalize_text(value: str) -> str:
    text = unicodedata.normalize("NFKD", value or "")
    text = "".join(ch for ch in text if not unicodedata.combining(ch))
    return text.lower()


def _contains_phrase(haystack: str, phrase: str) -> bool:
    pattern = r"(?<!\w)" + re.escape(_normalize_text(phrase)) + r"(?!\w)"
    return re.search(pattern, haystack) is not None


def extract_news_entity_filters(question: str) -> tuple[list[str], list[str]]:
    text = _normalize_text(question)
    entities = sorted(
        canonical
        for canonical, aliases in _ENTITY_ALIASES.items()
        if any(_contains_phrase(text, alias) for alias in aliases)
    )
    themes = sorted(
        theme
        for theme, keywords in _THEME_KEYWORDS.items()
        if any(_contains_phrase(text, keyword) for keyword in keywords)
    )
    return entities, themes


def should_fetch_news_context(question: str, query_context: Optional[dict[str, Any]] = None) -> bool:
    """Return True when the question looks like a ticker-news request."""
    text = (question or "").strip().lower()
    if not text:
        return False
    if any(keyword in text for keyword in _NEWS_KEYWORDS):
        return True
    entities, themes = extract_news_entity_filters(question)
    if entities or themes:
        return True
    return bool(resolve_instrument_symbols(question, query_context) or extract_candidate_symbols(question, query_context))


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
            f"Entities: {', '.join((article.get('metadata_') or {}).get('entity_keys') or []) or 'n/a'}",
            f"Themes: {', '.join((article.get('metadata_') or {}).get('themes') or []) or 'n/a'}",
            f"URL: {article.get('url') or 'n/a'}",
            "Summary:",
            summary,
        ]
    )


def _display_domain(link: str | None) -> str | None:
    if not link:
        return None
    parsed = urlparse(link)
    return parsed.netloc or link


def _build_article_source(article: dict[str, Any], index: int) -> dict[str, Any]:
    url = article.get("url") or None
    published_at = article.get("published_at") or article.get("crawled_at")
    summary = article.get("summary") or article.get("content") or article.get("title") or ""
    if len(summary) > 500:
        summary = summary[:497] + "..."
    return {
        "documentId": str(article.get("id") or url or f"news-{index}"),
        "title": str(article.get("title") or "Untitled"),
        "page": index,
        "snippet": str(summary),
        "score": round(max(0.0, 1.0 - (index - 1) * 0.05), 4),
        "chunkId": None,
        "sourceType": "news",
        "url": url,
        "displayUrl": _display_domain(url) or str(article.get("source") or url or "news"),
        "publishedAt": str(published_at) if published_at is not None else None,
    }


async def fetch_news_context_texts(
    question: str,
    authorization: Optional[str],
    *,
    query_context: Optional[dict[str, Any]] = None,
    limit_per_symbol: int = 5,
) -> tuple[list[str], list[dict[str, Any]]]:
    """Fetch latest system news articles and return both prompt text and source metadata."""
    base = (settings.NEWS_CRAWLER_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return [], []
    if not authorization or not authorization.lower().startswith("bearer "):
        return [], []
    if not should_fetch_news_context(question, query_context):
        return [], []

    symbols = extract_candidate_symbols(question, query_context)
    entities, themes = extract_news_entity_filters(question)
    if not symbols and not entities and not themes:
        return [], []

    timeout = httpx.Timeout(settings.NEWS_CRAWLER_API_TIMEOUT_SECONDS)
    contexts: list[str] = []
    sources: list[dict[str, Any]] = []
    seen_articles: set[str] = set()
    seen_source_keys: set[str] = set()

    async with httpx.AsyncClient(timeout=timeout) as client:
        for symbol in symbols:
            url = f"{base}/api/news/v1/articles/by-ticker/{quote(symbol, safe='')}?limit={int(limit_per_symbol)}&offset=0"
            payload = await _fetch_article_list(client, authorization, url)
            if not payload:
                continue

            items = payload.get("items") if isinstance(payload, dict) else None
            if not isinstance(items, list) or not items:
                continue

            selected_articles = [
                item
                for item in items
                if isinstance(item, dict) and _mark_article_seen(item, seen_articles)
            ]
            if not selected_articles:
                continue

            article_blocks: list[str] = []
            for idx, article in enumerate(selected_articles, start=1):
                article_blocks.append(_format_article(article, idx))
                source = _build_article_source(article, idx)
                source_key = str(source.get("url") or source.get("documentId"))
                if source_key in seen_source_keys:
                    continue
                seen_source_keys.add(source_key)
                sources.append(source)

            contexts.append(
                "\n\n".join(
                    [f"### Latest system news for {symbol}"] + article_blocks
                )
            )

        for entity in entities:
            url = f"{base}/api/news/v1/articles?entity={quote(entity, safe='')}&limit={int(limit_per_symbol)}&offset=0"
            payload = await _fetch_article_list(client, authorization, url)
            if not payload:
                continue
            items = payload.get("items") if isinstance(payload, dict) else None
            if not isinstance(items, list) or not items:
                continue
            selected_articles = [
                item
                for item in items
                if isinstance(item, dict) and _mark_article_seen(item, seen_articles)
            ]
            if selected_articles:
                article_blocks = []
                for idx, article in enumerate(selected_articles, start=1):
                    article_blocks.append(_format_article(article, idx))
                    source = _build_article_source(article, idx)
                    source_key = str(source.get("url") or source.get("documentId"))
                    if source_key in seen_source_keys:
                        continue
                    seen_source_keys.add(source_key)
                    sources.append(source)
                contexts.append("\n\n".join([f"### Latest system news for entity {entity}"] + article_blocks))

        for theme in themes:
            url = f"{base}/api/news/v1/articles?theme={quote(theme, safe='')}&limit={int(limit_per_symbol)}&offset=0"
            payload = await _fetch_article_list(client, authorization, url)
            if not payload:
                continue
            items = payload.get("items") if isinstance(payload, dict) else None
            if not isinstance(items, list) or not items:
                continue
            selected_articles = [
                item
                for item in items
                if isinstance(item, dict) and _mark_article_seen(item, seen_articles)
            ]
            if selected_articles:
                article_blocks = []
                for idx, article in enumerate(selected_articles, start=1):
                    article_blocks.append(_format_article(article, idx))
                    source = _build_article_source(article, idx)
                    source_key = str(source.get("url") or source.get("documentId"))
                    if source_key in seen_source_keys:
                        continue
                    seen_source_keys.add(source_key)
                    sources.append(source)
                contexts.append("\n\n".join([f"### Latest system news for theme {theme}"] + article_blocks))

    return contexts, sources


async def _fetch_article_list(
    client: httpx.AsyncClient,
    authorization: str,
    url: str,
) -> dict[str, Any] | None:
    try:
        resp = await client.get(
            url,
            headers={"Authorization": authorization, "Accept": "application/json"},
        )
        if resp.status_code >= 400:
            logger.info("News articles unavailable: url=%s http=%s", url, resp.status_code)
            return None
        payload = resp.json()
        return payload if isinstance(payload, dict) else None
    except (httpx.RequestError, json.JSONDecodeError) as exc:
        logger.warning("Failed to fetch news context from %s: %s", url, exc)
        return None


def _mark_article_seen(article: dict[str, Any], seen_articles: set[str]) -> bool:
    article_key = str(article.get("id") or article.get("url") or "")
    if not article_key or article_key in seen_articles:
        return False
    seen_articles.add(article_key)
    return True
