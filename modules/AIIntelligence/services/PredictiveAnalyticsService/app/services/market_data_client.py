"""HTTP client for MarketDataService EOD bars (market_data.eod_bars via REST)."""

from __future__ import annotations

import logging
from datetime import date
from typing import Any, Optional

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)


def _internal_api_base() -> str:
    """MarketDataService internal S2S base (no JWT), e.g. http://host:5200/api/internal/v1."""
    base = (settings.MARKET_DATA_SERVICE_URL or "").rstrip("/")
    if not base:
        return ""
    if "/api/v1" in base:
        return base.replace("/api/v1", "/api/internal/v1", 1)
    return f"{base}/api/internal/v1"


async def fetch_live_quote(symbol: str) -> Optional[float]:
    """
    GET /api/internal/v1/quotes/{symbol} — server-to-server, no bearer token.
    """
    base = _internal_api_base()
    sym = (symbol or "").strip().upper()
    if not base or not sym:
        return None

    url = f"{base}/quotes/{sym}"
    try:
        async with httpx.AsyncClient(timeout=10.0) as client:
            resp = await client.get(url)
            if resp.status_code != 200:
                logger.warning(
                    "Internal quote HTTP %s for %s: %s",
                    resp.status_code,
                    sym,
                    resp.text[:200],
                )
                return None
            data = resp.json()
            price = data.get("lastPrice") or data.get("LastPrice") or data.get("price")
            if price is None:
                return None
            return float(price)
    except Exception as e:
        logger.warning("Internal quote fetch failed for %s: %s", sym, e)
        return None


async def fetch_eod_bars(
    symbol: str,
    bearer_token: str,
    *,
    exchange: Optional[str] = None,
    from_date: Optional[date] = None,
    to_date: Optional[date] = None,
    limit: int = 500,
) -> list[dict[str, Any]]:
    """
    GET /api/v1/eod/bars/{symbol} from MarketDataService.

    On failure (no URL, 4xx/5xx) returns an empty list.
    """
    base = (settings.MARKET_DATA_SERVICE_URL or "").rstrip("/")
    if not base:
        logger.debug("MARKET_DATA_SERVICE_URL not set; skipping EOD bars fetch")
        return []

    sym = (symbol or "").strip().upper()
    if not sym:
        return []

    # Base URL should include the API prefix, e.g. http://host:5200/api/v1 or https://gateway/api/market-data/v1
    url = f"{base}/eod/bars/{sym}"
    params: dict[str, str] = {"limit": str(max(1, min(limit, 100_000)))}
    if exchange:
        params["exchange"] = exchange.strip().upper()
    if from_date:
        params["from"] = from_date.isoformat()
    if to_date:
        params["to"] = to_date.isoformat()

    headers: dict[str, str] = {}
    if bearer_token:
        headers["Authorization"] = f"Bearer {bearer_token}"

    try:
        async with httpx.AsyncClient(timeout=30.0) as client:
            resp = await client.get(url, params=params, headers=headers or None)
            resp.raise_for_status()
            data = resp.json()
    except Exception as e:
        logger.warning("Failed to fetch EOD bars from %s: %s", base, e, exc_info=True)
        return []

    bars = data.get("bars") if isinstance(data, dict) else None
    return bars if isinstance(bars, list) else []


async def fetch_active_symbols(bearer_token: Optional[str] = None) -> list[str]:
    """
    GET /api/v1/symbols from MarketDataService.
    Returns list of active ticker symbols.
    """
    base = (settings.MARKET_DATA_SERVICE_URL or "").rstrip("/")
    if not base:
        return []

    # The /symbols endpoint used for background discovery is moved to an internal unauthenticated path
    internal_base = base.replace("/api/v1", "/api/internal/v1")
    url = f"{internal_base}/symbols"
    headers = {}
    if bearer_token:
        headers["Authorization"] = f"Bearer {bearer_token}"

    try:
        async with httpx.AsyncClient(timeout=10.0) as client:
            resp = await client.get(url, headers=headers)
            resp.raise_for_status()
            data = resp.json()
            # Expecting list of { "symbol": "...", "isActive": true, ... }
            return [s["symbol"] for s in data if s.get("isActive") is True]
    except Exception as e:
        logger.warning("Failed to fetch symbols from MarketDataService: %s", e)
        return []


def avg_daily_close_return_pct(bars: list[dict[str, Any]]) -> Optional[float]:
    """Mean close-to-close return over consecutive bars (as percentage), or None if insufficient data."""
    if len(bars) < 2:
        return None
    closes: list[float] = []
    for b in bars:
        c = b.get("close")
        if isinstance(c, (int, float)):
            closes.append(float(c))
        elif isinstance(c, str):
            try:
                closes.append(float(c))
            except ValueError:
                return None
        else:
            return None
    if len(closes) < 2:
        return None
    rets: list[float] = []
    for i in range(1, len(closes)):
        prev, cur = closes[i - 1], closes[i]
        if prev > 0:
            rets.append((cur - prev) / prev)
    if not rets:
        return None
    return (sum(rets) / len(rets)) * 100.0
