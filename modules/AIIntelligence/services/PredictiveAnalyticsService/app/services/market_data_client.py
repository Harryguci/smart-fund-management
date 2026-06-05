"""HTTP client for MarketDataService EOD bars (market_data.eod_bars via REST)."""

from __future__ import annotations

import logging
from datetime import date
from typing import Any, Optional

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)


def _service_host_base() -> str:
    """MarketDataService host root, e.g. http://host:5200 (strips /api/v1 suffix)."""
    base = (settings.MARKET_DATA_SERVICE_URL or "").rstrip("/")
    if not base:
        return ""
    if base.endswith("/api/v1"):
        return base[: -len("/api/v1")]
    return base


def _internal_api_base() -> str:
    """MarketDataService internal S2S base (no JWT), e.g. http://host:5200/api/internal/v1."""
    host = _service_host_base()
    return f"{host}/api/internal/v1" if host else ""


def _public_api_base() -> str:
    """MarketDataService public API base, e.g. http://host:5200/api/v1."""
    host = _service_host_base()
    return f"{host}/api/v1" if host else ""


def _normalize_bearer_token(bearer_token: Optional[str]) -> Optional[str]:
    token = (bearer_token or "").strip()
    return token or None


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


def _history_points_to_bars(points: list[dict[str, Any]]) -> list[dict[str, Any]]:
    """Map internal quote history points to EOD-like bar dicts."""
    bars: list[dict[str, Any]] = []
    for point in points:
        close = (
            point.get("close")
            or point.get("Close")
            or point.get("lastPrice")
            or point.get("LastPrice")
        )
        if close is None:
            continue
        bar_date = (
            point.get("barDate")
            or point.get("BarDate")
            or point.get("tsUtc")
            or point.get("TsUtc")
        )
        bars.append(
            {
                "barDate": bar_date,
                "close": close,
                "open": point.get("open") or point.get("Open") or close,
                "high": point.get("high") or point.get("High") or close,
                "low": point.get("low") or point.get("Low") or close,
                "volume": point.get("volume") or point.get("Volume"),
            }
        )
    return bars


async def _fetch_eod_bars_internal(
    symbol: str,
    *,
    from_date: Optional[date] = None,
    to_date: Optional[date] = None,
    limit: int = 500,
) -> list[dict[str, Any]]:
    """GET /api/internal/v1/history/{symbol} — server-to-server, no bearer token."""
    base = _internal_api_base()
    sym = (symbol or "").strip().upper()
    if not base or not sym:
        return []

    url = f"{base}/history/{sym}"
    params: dict[str, str] = {"limit": str(max(1, min(limit, 100_000)))}
    if from_date:
        params["from"] = from_date.isoformat()
    if to_date:
        params["to"] = to_date.isoformat()

    try:
        async with httpx.AsyncClient(timeout=30.0) as client:
            resp = await client.get(url, params=params)
            if resp.status_code != 200:
                logger.warning(
                    "Internal history HTTP %s for %s: %s",
                    resp.status_code,
                    sym,
                    resp.text[:200],
                )
                return []
            data = resp.json()
    except Exception as e:
        logger.warning("Internal history fetch failed for %s: %s", sym, e)
        return []

    points = data.get("points") if isinstance(data, dict) else None
    if not isinstance(points, list):
        return []
    return _history_points_to_bars(points)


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
    Fetch EOD bars from MarketDataService.

    Uses JWT-backed /api/v1/eod/bars when a valid bearer token is present;
    otherwise falls back to unauthenticated /api/internal/v1/history.
    """
    sym = (symbol or "").strip().upper()
    if not sym:
        return []

    token = _normalize_bearer_token(bearer_token)
    if not token:
        bars = await _fetch_eod_bars_internal(
            sym,
            from_date=from_date,
            to_date=to_date,
            limit=limit,
        )
        if bars:
            logger.debug("Fetched %d internal history bars for %s", len(bars), sym)
        return bars

    base = _public_api_base()
    if not base:
        logger.debug("MARKET_DATA_SERVICE_URL not set; skipping EOD bars fetch")
        return []

    url = f"{base}/eod/bars/{sym}"
    params: dict[str, str] = {"limit": str(max(1, min(limit, 100_000)))}
    if exchange:
        params["exchange"] = exchange.strip().upper()
    if from_date:
        params["from"] = from_date.isoformat()
    if to_date:
        params["to"] = to_date.isoformat()

    headers = {"Authorization": f"Bearer {token}"}

    try:
        async with httpx.AsyncClient(timeout=30.0) as client:
            resp = await client.get(url, params=params, headers=headers)
            resp.raise_for_status()
            data = resp.json()
    except Exception as e:
        logger.warning("Failed to fetch EOD bars from %s: %s", base, e, exc_info=True)
        return await _fetch_eod_bars_internal(
            sym,
            from_date=from_date,
            to_date=to_date,
            limit=limit,
        )

    bars = data.get("bars") if isinstance(data, dict) else None
    return bars if isinstance(bars, list) else []


async def fetch_active_symbols(bearer_token: Optional[str] = None) -> list[str]:
    """
    GET /api/v1/symbols from MarketDataService.
    Returns list of active ticker symbols.
    """
    internal_base = _internal_api_base()
    if not internal_base:
        return []

    url = f"{internal_base}/symbols"
    headers = {}
    token = _normalize_bearer_token(bearer_token)
    if token:
        headers["Authorization"] = f"Bearer {token}"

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
