"""Fetch live market-data context for stock-symbol questions."""

from __future__ import annotations

import json
import logging
import re
from typing import Any, Optional
from urllib.parse import quote

import httpx

from app.core.config import settings
from app.services.instrument_resolver import resolve_instrument_symbols

logger = logging.getLogger(__name__)

_SYMBOL_PATTERN = re.compile(r"\b[A-Za-z0-9]{2,10}\b")
_STOPWORDS = {
    "NAV",
    "AUM",
    "ETF",
    "USD",
    "VND",
    "API",
    "RAG",
    "ETL",
    "AI",
}


def extract_candidate_symbols(question: str, query_context: Optional[dict[str, Any]] = None) -> list[str]:
    """Extract likely market symbols from question/UI context."""
    symbols: list[str] = []
    seen: set[str] = set()

    for symbol in resolve_instrument_symbols(question, query_context):
        if symbol and symbol not in seen:
            seen.add(symbol)
            symbols.append(symbol)

    for match in _SYMBOL_PATTERN.findall(question or ""):
        normalized = match.strip().upper()
        if not normalized:
            continue
        if normalized in _STOPWORDS:
            continue
        # Only accept tokens that already look like tickers in the original text:
        # all-uppercase, digits, or a mixed token like VN30.
        if match != match.upper() and not any(char.isdigit() for char in match):
            continue
        if normalized not in seen:
            seen.add(normalized)
            symbols.append(normalized)

    if isinstance(query_context, dict):
        raw_symbols = query_context.get("symbols")
        if isinstance(raw_symbols, list):
            for item in raw_symbols:
                symbol = str(item).strip().upper()
                if symbol and symbol not in seen:
                    seen.add(symbol)
                    symbols.append(symbol)

    return symbols[:3]


def _format_history_points(points: list[dict[str, Any]]) -> str:
    lines: list[str] = []
    for point in points[:5]:
        lines.append(
            f"- {point.get('tsUtc')}: lastPrice={point.get('lastPrice')} volume={point.get('volume')} provider={point.get('provider')}"
        )
    return "\n".join(lines)


def _format_quote_payload(symbol: str, quote_data: dict[str, Any], history_data: dict[str, Any] | None) -> str:
    lines = [
        f"[Live market data - {symbol}]",
        f"Symbol: {quote_data.get('symbol') or symbol}",
        f"Currency: {quote_data.get('currency')}",
        f"Last price: {quote_data.get('lastPrice')}",
        f"Previous last price: {quote_data.get('previousLastPrice')}",
        f"Change: {quote_data.get('change')}",
        f"Change percent: {quote_data.get('changePercent')}",
        f"Bid: {quote_data.get('bid')}",
        f"Ask: {quote_data.get('ask')}",
        f"Volume: {quote_data.get('volume')}",
        f"Timestamp UTC: {quote_data.get('tsUtc')}",
        f"Provider: {quote_data.get('provider')}",
    ]
    if isinstance(history_data, dict):
        points = history_data.get("points")
        if isinstance(points, list) and points:
            lines.append("Recent history:")
            lines.append(_format_history_points([p for p in points if isinstance(p, dict)]))
    return "\n".join(lines)


async def fetch_market_context_texts(
    question: str,
    authorization: Optional[str],
    *,
    query_context: Optional[dict[str, Any]] = None,
) -> list[str]:
    """Fetch quote/history context for symbols mentioned in the question or UI context."""
    base = (settings.MARKET_DATA_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return []
    if not authorization or not authorization.lower().startswith("bearer "):
        return []

    symbols = extract_candidate_symbols(question, query_context)
    if not symbols:
        return []

    timeout = httpx.Timeout(settings.MARKET_DATA_API_TIMEOUT_SECONDS)
    contexts: list[str] = []

    async with httpx.AsyncClient(timeout=timeout) as client:
        for symbol in symbols:
            quote_url = f"{base}/api/market-data/v1/quotes/{quote(symbol, safe='')}"
            history_url = f"{base}/api/market-data/v1/history/{quote(symbol, safe='')}?limit=5"

            try:
                quote_resp = await client.get(
                    quote_url,
                    headers={"Authorization": authorization, "Accept": "application/json"},
                )
                if quote_resp.status_code >= 400:
                    logger.info("Market quote unavailable for %s: http=%s", symbol, quote_resp.status_code)
                    continue
                quote_data = quote_resp.json()
                if not isinstance(quote_data, dict):
                    continue

                history_data: dict[str, Any] | None = None
                history_resp = await client.get(
                    history_url,
                    headers={"Authorization": authorization, "Accept": "application/json"},
                )
                if history_resp.status_code < 400:
                    payload = history_resp.json()
                    if isinstance(payload, dict):
                        history_data = payload

                contexts.append(_format_quote_payload(symbol, quote_data, history_data))
            except (httpx.RequestError, json.JSONDecodeError) as exc:
                logger.warning("Failed to fetch market context for %s: %s", symbol, exc)

    return contexts
