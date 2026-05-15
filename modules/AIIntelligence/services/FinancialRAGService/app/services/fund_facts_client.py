"""Fetch authoritative fund metrics from Fund Balance admin API (via gateway)."""

from __future__ import annotations

import json
import logging
import re
from typing import Any, Optional
from urllib.parse import quote

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)

_QUESTION_DATE_PATTERNS = (
    re.compile(r"\b(\d{4})-(\d{2})-(\d{2})\b"),
    re.compile(r"\b(\d{2})/(\d{2})/(\d{4})\b"),
)


def format_fund_admin_payload(data: dict[str, Any]) -> str:
    """Turn FundDetailsDto / FundSummaryDto JSON into a short bullet list for the LLM."""
    lines: list[str] = []
    fields: list[tuple[str, str]] = [
        ("fundId", "Fund ID"),
        ("name", "Fund name"),
        ("currency", "Currency"),
        ("nav", "NAV"),
        ("navDate", "NAV as-of"),
        ("aum", "AUM"),
        ("aumChange1d", "AUM change (1d)"),
        ("cashPercentage", "Cash %"),
        ("investorCount", "Investor count"),
        ("status", "Status"),
        ("isDeleted", "Is deleted"),
        ("createdAtUtc", "Created at (UTC)"),
        ("updatedAtUtc", "Updated at (UTC)"),
    ]
    for key, label in fields:
        if key not in data:
            continue
        val = data[key]
        if val is None:
            continue
        lines.append(f"- {label}: {val}")
    return "\n".join(lines)


def format_client_context_dict(ctx: dict[str, Any]) -> str:
    """Serialize UI query context (portfolio, symbols, view) for the prompt."""
    try:
        return json.dumps(ctx, ensure_ascii=False, indent=2)
    except (TypeError, ValueError):
        return str(ctx)


def extract_date_from_question(question: str) -> Optional[str]:
    """Extract a YYYY-MM-DD date from a natural-language question."""
    text = (question or "").strip()
    if not text:
        return None

    iso_match = _QUESTION_DATE_PATTERNS[0].search(text)
    if iso_match:
        year, month, day = iso_match.groups()
        return f"{year}-{month}-{day}"

    dmy_match = _QUESTION_DATE_PATTERNS[1].search(text)
    if dmy_match:
        day, month, year = dmy_match.groups()
        return f"{year}-{month}-{day}"

    return None


async def fetch_fund_facts_summary_text(
    fund_id: str,
    authorization: Optional[str],
) -> Optional[str]:
    """
    GET {FUND_ADMIN_API_BASE_URL}/api/admin/funds/{fundId} with forwarded Bearer token.

    Returns None if base URL unset, missing auth, HTTP error, or invalid JSON.
    """
    base = (settings.FUND_ADMIN_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return None
    if not authorization or not authorization.lower().startswith("bearer "):
        return None

    url = f"{base}/api/admin/funds/{quote(fund_id, safe='')}"
    timeout = httpx.Timeout(settings.FUND_ADMIN_API_TIMEOUT_SECONDS)
    try:
        async with httpx.AsyncClient(timeout=timeout) as client:
            resp = await client.get(
                url,
                headers={
                    "Authorization": authorization,
                    "Accept": "application/json",
                },
            )
    except httpx.RequestError as e:
        logger.warning("Fund admin API request failed for %s: %s", fund_id, e)
        return None

    if resp.status_code == 404:
        logger.info("Fund admin API returned 404 for fund_id=%s", fund_id)
        return None
    if resp.status_code >= 400:
        logger.warning(
            "Fund admin API HTTP %s for fund_id=%s: %s",
            resp.status_code,
            fund_id,
            resp.text[:500],
        )
        return None

    try:
        data = resp.json()
    except json.JSONDecodeError:
        logger.warning("Fund admin API returned non-JSON for fund_id=%s", fund_id)
        return None

    if not isinstance(data, dict):
        return None

    text = format_fund_admin_payload(data)
    return text if text else None


def format_nav_history_payload(entries: list[dict[str, Any]]) -> str:
    """Turn NAV history JSON into a short bullet list for the LLM."""
    lines: list[str] = []
    for item in entries[:5]:
        calculation_date = item.get("calculationDate")
        nav_per_share = item.get("navPerShare")
        total_assets = item.get("totalAssets")
        total_liabilities = item.get("totalLiabilities")
        outstanding_shares = item.get("outstandingShares")
        status = item.get("status")
        lines.append(
            "\n".join(
                [
                    f"- Calculation date: {calculation_date}",
                    f"  NAV/share: {nav_per_share}",
                    f"  Total assets: {total_assets}",
                    f"  Total liabilities: {total_liabilities}",
                    f"  Outstanding shares: {outstanding_shares}",
                    f"  Status: {status}",
                ]
            )
        )
    return "\n".join(lines)


async def fetch_fund_nav_history_summary_text(
    fund_id: str,
    authorization: Optional[str],
    *,
    from_date: str,
    to_date: Optional[str] = None,
) -> Optional[str]:
    """
    GET {FUND_ADMIN_API_BASE_URL}/api/admin/funds/{fundId}/nav/history for a date range.

    Returns None if base URL unset, missing auth, HTTP error, or no entries.
    """
    base = (settings.FUND_ADMIN_API_BASE_URL or "").strip().rstrip("/")
    if not base:
        return None
    if not authorization or not authorization.lower().startswith("bearer "):
        return None

    end_date = to_date or from_date
    url = (
        f"{base}/api/admin/funds/{quote(fund_id, safe='')}/nav/history"
        f"?fromDate={quote(from_date, safe='')}&toDate={quote(end_date, safe='')}&page=1&pageSize=20"
    )
    timeout = httpx.Timeout(settings.FUND_ADMIN_API_TIMEOUT_SECONDS)
    try:
        async with httpx.AsyncClient(timeout=timeout) as client:
            resp = await client.get(
                url,
                headers={
                    "Authorization": authorization,
                    "Accept": "application/json",
                },
            )
    except httpx.RequestError as e:
        logger.warning("Fund NAV history request failed for %s: %s", fund_id, e)
        return None

    if resp.status_code == 404:
        logger.info("Fund NAV history returned 404 for fund_id=%s", fund_id)
        return None
    if resp.status_code >= 400:
        logger.warning(
            "Fund NAV history HTTP %s for fund_id=%s: %s",
            resp.status_code,
            fund_id,
            resp.text[:500],
        )
        return None

    try:
        data = resp.json()
    except json.JSONDecodeError:
        logger.warning("Fund NAV history returned non-JSON for fund_id=%s", fund_id)
        return None

    if not isinstance(data, list) or not data:
        return None

    text = format_nav_history_payload([item for item in data if isinstance(item, dict)])
    return text if text else None
