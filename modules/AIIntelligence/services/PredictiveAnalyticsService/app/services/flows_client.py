"""Client to fetch fund flows from FundBalanceService."""

from __future__ import annotations

import logging
from collections import defaultdict
from datetime import date, timedelta
from typing import Any, Optional

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)

# Default lookback for historical flows (days)
LOOKBACK_DAYS = 90


def _parse_flow_entry(raw: dict[str, Any]) -> tuple[date, float]:
    """Return (date, signed_amount): subscription positive, redemption negative."""
    created = raw.get("createdAt")
    if isinstance(created, str):
        day = date.fromisoformat(created.split("T")[0])
    else:
        day = date.today()
    raw_type = (raw.get("type") or "").lower()
    amount = float(raw.get("amount", 0))
    if raw_type == "redemption":
        amount = -amount
    return day, amount


async def fetch_flows(
    fund_id: str,
    bearer_token: str,
    from_date: Optional[date] = None,
    to_date: Optional[date] = None,
) -> list[dict[str, Any]]:
    """
    Fetch flows from FundBalanceService. Returns raw list of flow entries.

    On failure (no URL, 4xx/5xx) returns empty list.
    """
    base = (settings.FUND_BALANCE_SERVICE_URL or "").rstrip("/")
    if not base:
        logger.debug("FUND_BALANCE_SERVICE_URL not set; skipping flows fetch")
        return []

    to_date = to_date or date.today()
    from_date = from_date or (to_date - timedelta(days=LOOKBACK_DAYS))

    params = {
        "fundId": fund_id,
        "fromDate": from_date.isoformat(),
        "toDate": to_date.isoformat(),
        "pageSize": "500",
    }
    url = f"{base}/api/admin/funds/flows"
    headers = {"Authorization": f"Bearer {bearer_token}"}

    try:
        async with httpx.AsyncClient(timeout=30.0) as client:
            resp = await client.get(url, params=params, headers=headers)
            resp.raise_for_status()
            data = resp.json()
            return data if isinstance(data, list) else []
    except Exception as e:
        logger.warning("Failed to fetch flows from %s: %s", base, e, exc_info=True)
        return []


def aggregate_net_flow_by_day(raw_flows: list[dict[str, Any]]) -> dict[date, float]:
    """Aggregate raw flow entries into daily net flow (date -> net flow)."""
    by_day: dict[date, float] = defaultdict(float)
    for raw in raw_flows:
        day, amount = _parse_flow_entry(raw)
        by_day[day] += amount
    return dict(by_day)
