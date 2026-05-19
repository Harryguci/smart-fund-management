"""Verify investor access to a fund via Fund Balance certificate positions."""

from __future__ import annotations

import json
import logging
from typing import Any, Optional

import httpx
from fastapi import HTTPException, status

from app.core.config import settings

logger = logging.getLogger(__name__)

INVESTOR_PRIVATE_DOC_TYPE = "investor_private"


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
        logger.warning("Fund balance request failed for %s: %s", url, exc)
        return None

    if resp.status_code >= 400:
        logger.info("Fund balance request returned http=%s for %s", resp.status_code, url)
        return None

    try:
        return resp.json()
    except json.JSONDecodeError:
        logger.warning("Fund balance returned non-JSON for %s", url)
        return None


def _extract_fund_ids(positions_payload: Any) -> set[str]:
    fund_ids: set[str] = set()
    if not isinstance(positions_payload, list):
        return fund_ids
    for item in positions_payload:
        if not isinstance(item, dict):
            continue
        fund_id = str(item.get("fundId") or "").strip()
        if fund_id:
            fund_ids.add(fund_id)
    return fund_ids


async def fetch_investor_fund_ids(authorization: Optional[str]) -> set[str]:
    """Return fund IDs the investor holds certificate positions in."""
    base = (settings.FUND_BALANCE_API_BASE_URL or "").strip().rstrip("/")
    if not base or not authorization or not authorization.lower().startswith("bearer "):
        return set()

    url = f"{base}/api/fund-balance/v1/certificates/positions/me/all"
    timeout = httpx.Timeout(settings.FUND_BALANCE_API_TIMEOUT_SECONDS)
    async with httpx.AsyncClient(timeout=timeout) as client:
        payload = await _get_json(client, url, authorization)
        fund_ids = _extract_fund_ids(payload)
        if fund_ids:
            return fund_ids

        # Fallback when /all is unavailable: single default-fund position.
        fallback_url = f"{base}/api/fund-balance/v1/certificates/positions/me?fundId=default-fund"
        single = await _get_json(client, fallback_url, authorization)
        if isinstance(single, dict) and single.get("fundId"):
            return {str(single["fundId"]).strip()}
    return set()


async def assert_investor_has_fund_access(
    fund_id: str,
    authorization: Optional[str],
) -> None:
    """Raise 403 if the investor has no certificate position in the fund."""
    normalized = (fund_id or "").strip()
    if not normalized:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="fundId is required",
        )

    allowed = await fetch_investor_fund_ids(authorization)
    if normalized not in allowed:
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="You do not have access to this fund.",
        )
