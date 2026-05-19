"""Build live investor holdings context from Fund Balance investor APIs."""

from __future__ import annotations

import json
import logging
from typing import Any, Optional

import httpx

from app.core.config import settings
from app.services.investor_fund_access_client import _get_json

logger = logging.getLogger(__name__)

_HOLDINGS_KEYWORDS = (
    "portfolio",
    "holding",
    "holdings",
    "position",
    "positions",
    "units",
    "ownership",
    "certificate",
    "nav",
    "balance",
    "wallet",
    "fund allocation",
    "my fund",
)


def should_fetch_investor_holdings_context(
    question: str,
    query_context: Optional[dict[str, Any]] = None,
) -> bool:
    text = (question or "").strip().lower()
    if any(keyword in text for keyword in _HOLDINGS_KEYWORDS):
        return True
    if not isinstance(query_context, dict):
        return False
    return bool(query_context.get("includePortfolioContext"))


async def fetch_investor_holdings_context_text(
    fund_id: str,
    authorization: Optional[str],
    *,
    question: str = "",
    query_context: Optional[dict[str, Any]] = None,
) -> Optional[str]:
    """Summarize the investor's certificate position and wallet for a fund."""
    if not should_fetch_investor_holdings_context(question, query_context):
        return None

    base = (settings.FUND_BALANCE_API_BASE_URL or "").strip().rstrip("/")
    if not base or not authorization or not authorization.lower().startswith("bearer "):
        return None

    timeout = httpx.Timeout(settings.FUND_BALANCE_API_TIMEOUT_SECONDS)
    async with httpx.AsyncClient(timeout=timeout) as client:
        position_url = (
            f"{base}/api/fund-balance/v1/certificates/positions/me"
            f"?fundId={fund_id}"
        )
        position_payload = await _get_json(client, position_url, authorization)

        wallet_url = f"{base}/api/fund-balance/v1/balances/summary"
        wallet_payload = await _get_json(client, wallet_url, authorization)

    lines = ["[Live investor holdings context]", f"Fund ID: {fund_id}"]

    if isinstance(position_payload, dict):
        units = position_payload.get("unitsBalance")
        outstanding = position_payload.get("totalFundUnitsOutstanding")
        ownership = position_payload.get("ownershipPercentage")
        updated = position_payload.get("updatedAtUtc")
        lines.extend(
            [
                f"Your certificate units: {units}",
                f"Total fund units outstanding: {outstanding}",
                f"Your ownership %: {ownership}",
                f"Position last updated (UTC): {updated}",
            ]
        )
    else:
        lines.append("Certificate position: unavailable")

    if isinstance(wallet_payload, dict):
        lines.extend(
            [
                f"Wallet total balance: {wallet_payload.get('totalBalance')}",
                f"Wallet total credited: {wallet_payload.get('totalCredited')}",
                f"Wallet last transaction (UTC): {wallet_payload.get('lastTransactionAtUtc')}",
            ]
        )
        balances = wallet_payload.get("balances")
        if isinstance(balances, list) and balances:
            try:
                lines.append("Wallet balances by currency:")
                lines.append(json.dumps(balances[:5], ensure_ascii=False, indent=2))
            except (TypeError, ValueError):
                pass

    return "\n".join(lines)
