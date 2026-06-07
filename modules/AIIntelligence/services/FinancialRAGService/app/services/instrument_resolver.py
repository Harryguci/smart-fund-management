"""Resolve company names and aliases to canonical stock tickers from a JSON master file."""

from __future__ import annotations

import json
import logging
import unicodedata
from functools import lru_cache
from pathlib import Path
from typing import Any, Optional

from app.core.config import settings

logger = logging.getLogger(__name__)


def _normalize_text(value: str) -> str:
    text = unicodedata.normalize("NFKD", value or "")
    text = "".join(ch for ch in text if not unicodedata.combining(ch))
    return text.lower().strip()


def _token_score(alias: str) -> int:
    alias = _normalize_text(alias)
    if not alias:
        return 0
    return len(alias.replace(" ", ""))


def _default_master_path() -> Path:
    configured = (settings.INSTRUMENT_MASTER_JSON_PATH or "").strip()
    if configured:
        return Path(configured)
    return Path(__file__).resolve().parents[1] / "data" / "instrument_master.json"


@lru_cache(maxsize=1)
def _load_master_records() -> tuple[dict[str, Any], ...]:
    path = _default_master_path()
    if not path.exists():
        logger.warning("Instrument master JSON not found at %s", path)
        return ()

    try:
        payload = json.loads(path.read_text(encoding="utf-8"))
    except Exception as exc:  # pragma: no cover - defensive logging
        logger.warning("Failed to load instrument master JSON from %s: %s", path, exc)
        return ()

    if not isinstance(payload, list):
        logger.warning("Instrument master JSON must be an array: %s", path)
        return ()

    records: list[dict[str, Any]] = []
    for item in payload:
        if isinstance(item, dict) and item.get("symbol"):
            records.append(item)
    return tuple(records)


def _iter_aliases(record: dict[str, Any]) -> list[str]:
    aliases: list[str] = []
    for key in ("symbol", "company_name", "short_name"):
        value = record.get(key)
        if isinstance(value, str) and value.strip():
            aliases.append(value.strip())

    extra_aliases = record.get("aliases")
    if isinstance(extra_aliases, list):
        for item in extra_aliases:
            if isinstance(item, str) and item.strip():
                aliases.append(item.strip())
    return aliases


def resolve_instrument_matches(question: str, query_context: Optional[dict[str, Any]] = None) -> list[dict[str, Any]]:
    """Return matching instrument records for free-text or UI context."""
    text = _normalize_text(question or "")
    if not text and not isinstance(query_context, dict):
        return []

    direct_symbols: set[str] = set()
    context_names: list[str] = []
    if isinstance(query_context, dict):
        for key in ("symbols", "tickers"):
            raw = query_context.get(key)
            if isinstance(raw, list):
                for item in raw:
                    value = str(item).strip()
                    if value:
                        direct_symbols.add(value.upper())
        for key in ("companies", "companyNames"):
            raw = query_context.get(key)
            if isinstance(raw, list):
                for item in raw:
                    value = str(item).strip()
                    if value:
                        context_names.append(value)

    matched: list[dict[str, Any]] = []
    seen: set[str] = set()

    for record in _load_master_records():
        symbol = str(record.get("symbol") or "").strip().upper()
        if not symbol or symbol in seen:
            continue

        if symbol in direct_symbols:
            matched.append(record)
            seen.add(symbol)
            continue

        if context_names:
            record_aliases = {_normalize_text(alias) for alias in _iter_aliases(record) if _normalize_text(alias)}
            if any(_normalize_text(name) in record_aliases for name in context_names):
                matched.append(record)
                seen.add(symbol)
                continue

        aliases = sorted(_iter_aliases(record), key=_token_score, reverse=True)
        if any(_normalize_text(alias) and _normalize_text(alias) in text for alias in aliases):
            matched.append(record)
            seen.add(symbol)
            continue

    return matched


def resolve_instrument_symbols(question: str, query_context: Optional[dict[str, Any]] = None) -> list[str]:
    """Return canonical tickers resolved from the question or UI context."""
    return [str(record.get("symbol") or "").strip().upper() for record in resolve_instrument_matches(question, query_context) if record.get("symbol")]


def format_instrument_resolution_context(question: str, query_context: Optional[dict[str, Any]] = None) -> str | None:
    matches = resolve_instrument_matches(question, query_context)
    if not matches:
        return None

    lines = ["### Instrument resolution"]
    for record in matches[:10]:
        symbol = str(record.get("symbol") or "").strip().upper()
        company_name = str(record.get("company_name") or "").strip()
        short_name = str(record.get("short_name") or "").strip()
        exchange = str(record.get("exchange") or "").strip()
        aliases = record.get("aliases")
        alias_text = ""
        if isinstance(aliases, list):
            alias_list = [str(item).strip() for item in aliases if str(item).strip()]
            if alias_list:
                alias_text = f" | aliases: {', '.join(alias_list[:5])}"
        lines.append(
            f"- {company_name or short_name or symbol} -> {symbol}"
            + (f" | short_name: {short_name}" if short_name else "")
            + (f" | exchange: {exchange}" if exchange else "")
            + alias_text
        )
    return "\n".join(lines)
