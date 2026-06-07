"""Fetch news context from ETL materialized articles (guest-safe, no JWT)."""

from __future__ import annotations

import logging
from typing import Any, Optional

from sqlalchemy import text

from app.core.config import settings
from app.db.etl_session import get_etl_session_local
from app.services.market_context_client import extract_candidate_symbols
from app.services.news_context_client import (
    extract_news_entity_filters,
    should_fetch_news_context,
)

logger = logging.getLogger(__name__)

_ENTITY_SEARCH_TERMS: dict[str, tuple[str, ...]] = {
    "gold": ("gold", "vang", "gia vang"),
    "bitcoin": ("bitcoin", "btc", "crypto"),
    "ethereum": ("ethereum", "eth"),
    "federal-reserve": ("fed", "federal reserve", "fomc"),
    "ecb": ("ecb", "european central bank"),
    "sbv": ("sbv", "ngan hang nha nuoc"),
    "opec": ("opec",),
    "middle-east": ("middle east", "trung dong"),
    "iran": ("iran",),
    "russia": ("russia", "nga"),
    "ukraine": ("ukraine",),
    "china": ("china", "trung quoc"),
}

_THEME_SEARCH_TERMS: dict[str, tuple[str, ...]] = {
    "monetary-policy": ("interest rate", "rate cut", "rate hike", "lai suat", "tariff"),
    "inflation": ("inflation", "lam phat", "cpi"),
    "geopolitical-instability": ("war", "conflict", "sanction", "cang thang"),
    "earnings": ("earnings", "loi nhuan", "ket qua kinh doanh"),
    "major-corporate-event": ("merger", "acquisition", "bankruptcy", "ipo"),
    "energy-market": ("oil", "crude", "gia dau"),
    "safe-haven-flow": ("safe haven", "flight to safety"),
}


def _format_etl_article(row: dict[str, Any], index: int) -> str:
    published_at = row.get("published_at") or row.get("crawled_at") or "unknown"
    summary = row.get("summary") or row.get("content") or row.get("title") or ""
    if len(summary) > 500:
        summary = summary[:497] + "..."

    tickers = row.get("tickers") or []
    ticker_text = ", ".join(str(t) for t in tickers) if tickers else "n/a"

    return "\n".join(
        [
            f"[ETL news article {index}]",
            f"Title: {row.get('title') or 'Untitled'}",
            f"Source: {row.get('source') or 'unknown'}",
            f"Published: {published_at}",
            f"Tickers: {ticker_text}",
            f"URL: {row.get('url') or 'n/a'}",
            "Summary:",
            summary,
        ]
    )


def _display_domain(link: str | None) -> str | None:
    if not link:
        return None
    from urllib.parse import urlparse

    parsed = urlparse(link)
    return parsed.netloc or link


def _build_etl_article_source(row: dict[str, Any], index: int) -> dict[str, Any]:
    url = row.get("url") or None
    published_at = row.get("published_at") or row.get("crawled_at")
    summary = row.get("summary") or row.get("content") or row.get("title") or ""
    if len(summary) > 500:
        summary = summary[:497] + "..."
    return {
        "documentId": str(url or row.get("title") or f"etl-news-{index}"),
        "title": str(row.get("title") or "Untitled"),
        "page": index,
        "snippet": str(summary),
        "score": round(max(0.0, 1.0 - (index - 1) * 0.05), 4),
        "chunkId": None,
        "sourceType": "news",
        "url": url,
        "displayUrl": _display_domain(url) or str(row.get("source") or url or "news"),
        "publishedAt": str(published_at) if published_at is not None else None,
    }


def _collect_search_terms(
    question: str,
    query_context: Optional[dict[str, Any]],
) -> list[tuple[str, list[str]]]:
    """Return labeled search groups: (section label, keyword list)."""
    groups: list[tuple[str, list[str]]] = []
    seen_labels: set[str] = set()

    for symbol in extract_candidate_symbols(question, query_context):
        label = f"symbol {symbol}"
        if label not in seen_labels:
            seen_labels.add(label)
            groups.append((label, [symbol.lower()]))

    entities, themes = extract_news_entity_filters(question)
    for entity in entities:
        terms = list(_ENTITY_SEARCH_TERMS.get(entity, (entity.replace("-", " "),)))
        label = f"entity {entity}"
        if label not in seen_labels:
            seen_labels.add(label)
            groups.append((label, [t.lower() for t in terms]))

    for theme in themes:
        terms = list(_THEME_SEARCH_TERMS.get(theme, (theme.replace("-", " "),)))
        label = f"theme {theme}"
        if label not in seen_labels:
            seen_labels.add(label)
            groups.append((label, [t.lower() for t in terms]))

    return groups


async def _query_etl_articles(
    session,
    *,
    keywords: list[str],
    limit: int,
) -> list[dict[str, Any]]:
    if not keywords:
        return []

    clauses: list[str] = []
    params: dict[str, object] = {"limit": min(max(limit, 1), 20)}

    for index, keyword in enumerate(keywords[:8]):
        like_key = f"kw_like_{index}"
        exact_key = f"kw_exact_{index}"
        params[like_key] = f"%{keyword.lower()}%"
        params[exact_key] = keyword.lower()
        clauses.append(
            f"""(
                LOWER(COALESCE(title, '')) LIKE :{like_key}
                OR LOWER(COALESCE(summary, '')) LIKE :{like_key}
                OR LOWER(COALESCE(content, '')) LIKE :{like_key}
                OR EXISTS (
                    SELECT 1
                    FROM unnest(COALESCE(tickers, ARRAY[]::text[])) AS ticker_value
                    WHERE LOWER(ticker_value) = :{exact_key}
                )
                OR LOWER(COALESCE(metadata::text, '')) LIKE :{like_key}
            )"""
        )

    sql = text(
        f"""
        SELECT
            url,
            source,
            title,
            summary,
            content,
            published_at,
            crawled_at,
            tickers
        FROM etl_news_articles
        WHERE ({' OR '.join(clauses)})
        ORDER BY COALESCE(published_at, crawled_at) DESC, crawled_at DESC
        LIMIT :limit
        """
    )
    result = await session.execute(sql, params)
    return [dict(row) for row in result.mappings().all()]


async def fetch_etl_news_context_texts(
    question: str,
    *,
    query_context: Optional[dict[str, Any]] = None,
    limit_per_group: int = 5,
) -> tuple[list[str], list[dict[str, Any]]]:
    """Load recent news articles from SmartFund_ETL for anonymous guest RAG."""
    if not settings.ETL_DATABASE_URL:
        return [], []
    if not should_fetch_news_context(question, query_context):
        return [], []

    session_factory = get_etl_session_local()
    if session_factory is None:
        return [], []

    groups = _collect_search_terms(question, query_context)
    if not groups:
        return [], []

    contexts: list[str] = []
    sources: list[dict[str, Any]] = []
    seen_urls: set[str] = set()
    seen_source_keys: set[str] = set()

    try:
        async with session_factory() as session:
            for label, keywords in groups:
                rows = await _query_etl_articles(
                    session,
                    keywords=keywords,
                    limit=limit_per_group,
                )
                article_blocks: list[str] = []
                for index, row in enumerate(rows, start=1):
                    url = str(row.get("url") or "")
                    if url and url in seen_urls:
                        continue
                    if url:
                        seen_urls.add(url)
                    article_blocks.append(_format_etl_article(row, index))
                    source = _build_etl_article_source(row, index)
                    source_key = str(source.get("url") or source.get("documentId"))
                    if source_key in seen_source_keys:
                        continue
                    seen_source_keys.add(source_key)
                    sources.append(source)

                if article_blocks:
                    contexts.append(
                        "\n\n".join(
                            [f"### Latest ETL news ({label})"] + article_blocks
                        )
                    )
    except Exception as exc:
        logger.warning("Failed to load ETL news context: %s", exc, exc_info=True)
        return [], []

    return contexts, sources
