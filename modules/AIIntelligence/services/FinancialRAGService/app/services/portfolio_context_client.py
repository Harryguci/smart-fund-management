"""Fetch live portfolio profit/loss context for fund questions."""

from __future__ import annotations

import json
import logging
from decimal import Decimal, InvalidOperation
from typing import Any, Optional
from urllib.parse import quote

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)

_PORTFOLIO_KEYWORDS = (
    "profit",
    "loss",
    "p/l",
    "pnl",
    "gain",
    "return",
    "performance",
    "portfolio",
    "holding",
    "holdings",
    "position",
    "positions",
)


def should_fetch_portfolio_context(question: str, query_context: Optional[dict[str, Any]] = None) -> bool:
    text = (question or "").strip().lower()
    if any(keyword in text for keyword in _PORTFOLIO_KEYWORDS):
        return True
    if not isinstance(query_context, dict):
        return False
    return bool(query_context.get("portfolioId") or query_context.get("includePortfolioContext"))


def _to_decimal(value: Any) -> Decimal | None:
    if value is None:
        return None
    try:
        return Decimal(str(value))
    except (InvalidOperation, ValueError, TypeError):
        return None


def _fmt_decimal(value: Decimal | None) -> str:
    if value is None:
        return "n/a"
    return f"{value:,.2f}"


def _fmt_pct(value: Decimal | None) -> str:
    if value is None:
        return "n/a"
    return f"{value:,.2f}%"


async def _get_json(
    client: httpx.AsyncClient,
    url: str,
    authorization: str,
) -> Any | None:
    try:
        resp = await client.get(
            url,
            headers={"Authorization": authorization, "Accept": "application/json"},
        )
    except httpx.RequestError as exc:
        logger.warning("Portfolio context request failed for %s: %s", url, exc)
        return None

    if resp.status_code >= 400:
        logger.info("Portfolio context request returned http=%s for %s", resp.status_code, url)
        return None

    try:
        return resp.json()
    except json.JSONDecodeError:
        logger.warning("Portfolio context returned non-JSON for %s", url)
        return None


async def _resolve_portfolio(
    client: httpx.AsyncClient,
    fund_id: str,
    authorization: str,
    query_context: Optional[dict[str, Any]],
) -> dict[str, Any] | None:
    portfolio_id = query_context.get("portfolioId") if isinstance(query_context, dict) else None
    if portfolio_id:
        return {"portfolioId": str(portfolio_id), "fundId": fund_id}

    url = f"{settings.TRADING_API_BASE_URL.rstrip('/')}/api/admin/trading/portfolios?fundId={quote(fund_id, safe='')}"
    payload = await _get_json(client, url, authorization)
    if isinstance(payload, list) and payload:
        first = payload[0]
        if isinstance(first, dict) and first.get("portfolioId"):
            return first
    return None


async def _fetch_quotes(
    client: httpx.AsyncClient,
    authorization: str,
    symbols: list[str],
) -> dict[str, dict[str, Any]]:
    base = (settings.MARKET_DATA_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return {}

    quotes: dict[str, dict[str, Any]] = {}
    for symbol in symbols:
        url = f"{base}/api/market-data/v1/quotes/{quote(symbol, safe='')}"
        payload = await _get_json(client, url, authorization)
        if isinstance(payload, dict):
            quotes[symbol.upper()] = payload
    return quotes


def _resolve_portfolio_name(portfolio: dict[str, Any], query_context: Optional[dict[str, Any]]) -> str:
    if portfolio.get("name"):
        return str(portfolio["name"])
    if isinstance(query_context, dict) and query_context.get("portfolioName"):
        return str(query_context["portfolioName"])
    return "n/a"


async def fetch_portfolio_context_text(
    question: str,
    fund_id: str,
    authorization: Optional[str],
    *,
    query_context: Optional[dict[str, Any]] = None,
) -> Optional[str]:
    """Build a live portfolio P/L summary from trading positions and current quotes."""
    base = (settings.TRADING_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return None
    if not authorization or not authorization.lower().startswith("bearer "):
        return None
    if not should_fetch_portfolio_context(question, query_context):
        return None

    timeout = httpx.Timeout(settings.TRADING_API_TIMEOUT_SECONDS)
    async with httpx.AsyncClient(timeout=timeout) as client:
        portfolio = await _resolve_portfolio(client, fund_id, authorization, query_context)
        if not portfolio:
            return None

        portfolio_id = str(portfolio.get("portfolioId") or "").strip()
        if not portfolio_id:
            return None

        positions_url = f"{base}/api/admin/trading/portfolios/{quote(portfolio_id, safe='')}/positions"
        payload = await _get_json(client, positions_url, authorization)
        if not isinstance(payload, list):
            return None

        positions = [item for item in payload if isinstance(item, dict)]
        if not positions:
            return "\n".join(
                [
                    "[Live portfolio context]",
                    f"Fund ID: {fund_id}",
                    f"Portfolio ID: {portfolio_id}",
                    "Current portfolio has no open positions.",
                ]
            )

        symbols = []
        for position in positions:
            symbol = str(position.get("symbol") or "").strip().upper()
            if symbol and symbol not in symbols:
                symbols.append(symbol)

        quotes = await _fetch_quotes(client, authorization, symbols)

        total_cost_basis = Decimal("0")
        priced_cost_basis = Decimal("0")
        total_market_value = Decimal("0")
        detail_lines: list[str] = []
        missing_quotes: list[str] = []
        priced_positions = 0
        currency = None

        for position in positions:
            symbol = str(position.get("symbol") or "").strip().upper()
            quantity = _to_decimal(position.get("quantity")) or Decimal("0")
            avg_cost = _to_decimal(position.get("avgCost")) or Decimal("0")
            cost_basis = quantity * avg_cost
            total_cost_basis += cost_basis

            quote_data = quotes.get(symbol)
            last_price = _to_decimal(quote_data.get("lastPrice")) if quote_data else None
            if quote_data and quote_data.get("currency") and currency is None:
                currency = str(quote_data.get("currency"))

            if last_price is None:
                missing_quotes.append(symbol)
                if len(detail_lines) < 10:
                    detail_lines.append(
                        f"- {symbol}: quantity={quantity} avgCost={_fmt_decimal(avg_cost)} currentPrice=n/a unrealizedPnL=n/a"
                    )
                continue

            priced_positions += 1
            market_value = quantity * last_price
            unrealized_pnl = market_value - cost_basis
            total_market_value += market_value
            priced_cost_basis += cost_basis
            if len(detail_lines) < 10:
                detail_lines.append(
                    f"- {symbol}: quantity={quantity} avgCost={_fmt_decimal(avg_cost)} currentPrice={_fmt_decimal(last_price)} unrealizedPnL={_fmt_decimal(unrealized_pnl)}"
                )

        unrealized_total = total_market_value - priced_cost_basis if priced_positions else None
        unrealized_pct = (
            (unrealized_total / priced_cost_basis) * Decimal("100")
            if unrealized_total is not None and priced_cost_basis > 0
            else None
        )
        coverage_pct = (Decimal(priced_positions) / Decimal(len(positions)) * Decimal("100")) if positions else Decimal("0")

        lines = [
            "[Live portfolio context]",
            f"Fund ID: {fund_id}",
            f"Portfolio ID: {portfolio_id}",
            f"Portfolio name: {_resolve_portfolio_name(portfolio, query_context)}",
            f"Open positions: {len(positions)}",
            f"Quote coverage: {priced_positions}/{len(positions)} positions ({coverage_pct:.2f}%)",
            f"Currency: {currency or portfolio.get('baseCurrency') or 'n/a'}",
            f"Total cost basis (all open positions): {_fmt_decimal(total_cost_basis)}",
        ]

        if priced_positions:
            lines.extend(
                [
                    f"Current market value (priced positions): {_fmt_decimal(total_market_value)}",
                    f"Current unrealized profit/loss (priced positions): {_fmt_decimal(unrealized_total)}",
                    f"Current unrealized return (priced positions): {_fmt_pct(unrealized_pct)}",
                ]
            )
        else:
            lines.append("Current unrealized profit/loss is unavailable because no live quotes were returned.")

        if missing_quotes:
            lines.append(f"Missing live quotes for: {', '.join(missing_quotes[:10])}")

        lines.append("Position details:")
        lines.extend(detail_lines)
        lines.append("Realized profit/loss is not computed here because execution-level cost attribution is not available in this live context path.")
        return "\n".join(lines)
