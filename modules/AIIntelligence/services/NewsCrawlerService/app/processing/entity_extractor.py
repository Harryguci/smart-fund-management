"""Rule-based extraction of important financial entities and article themes."""

from __future__ import annotations

import re
import unicodedata
from typing import Any, Iterable


def _normalize_text(value: str) -> str:
    text = unicodedata.normalize("NFKD", value or "")
    text = "".join(ch for ch in text if not unicodedata.combining(ch))
    return text.lower()


def _contains_phrase(haystack: str, phrase: str) -> bool:
    pattern = r"(?<!\w)" + re.escape(_normalize_text(phrase)) + r"(?!\w)"
    return re.search(pattern, haystack) is not None


_ENTITY_DEFINITIONS: tuple[dict[str, Any], ...] = (
    {
        "canonical": "gold",
        "display": "Gold",
        "type": "ASSET_COMMODITY",
        "aliases": ("gold", "vang", "gia vang", "spot gold", "xauusd"),
        "themes": ("gold-market", "safe-haven-flow"),
    },
    {
        "canonical": "bitcoin",
        "display": "Bitcoin",
        "type": "ASSET_CRYPTO",
        "aliases": ("bitcoin", "btc", "btc/usd", "crypto"),
        "themes": ("bitcoin-market", "digital-assets"),
    },
    {
        "canonical": "ethereum",
        "display": "Ethereum",
        "type": "ASSET_CRYPTO",
        "aliases": ("ethereum", "eth"),
        "themes": ("digital-assets",),
    },
    {
        "canonical": "federal-reserve",
        "display": "Federal Reserve",
        "type": "ORG_POLICY",
        "aliases": ("fed", "federal reserve", "fomc"),
        "themes": ("monetary-policy",),
    },
    {
        "canonical": "ecb",
        "display": "European Central Bank",
        "type": "ORG_POLICY",
        "aliases": ("ecb", "european central bank"),
        "themes": ("monetary-policy",),
    },
    {
        "canonical": "sbv",
        "display": "State Bank of Vietnam",
        "type": "ORG_POLICY",
        "aliases": ("ngan hang nha nuoc", "state bank of vietnam", "sbv"),
        "themes": ("monetary-policy",),
    },
    {
        "canonical": "opec",
        "display": "OPEC",
        "type": "ORG_POLICY",
        "aliases": ("opec", "opec+"),
        "themes": ("energy-market", "commodity-supply"),
    },
    {
        "canonical": "middle-east",
        "display": "Middle East",
        "type": "GEO_REGION",
        "aliases": ("middle east", "trung dong"),
        "themes": ("geopolitical-instability",),
    },
    {
        "canonical": "strait-of-hormuz",
        "display": "Strait of Hormuz",
        "type": "GEO_REGION",
        "aliases": ("strait of hormuz", "hormuz"),
        "themes": ("geopolitical-instability", "energy-market"),
    },
    {
        "canonical": "iran",
        "display": "Iran",
        "type": "GEO_COUNTRY",
        "aliases": ("iran",),
        "themes": ("geopolitical-instability",),
    },
    {
        "canonical": "russia",
        "display": "Russia",
        "type": "GEO_COUNTRY",
        "aliases": ("russia", "nga"),
        "themes": ("geopolitical-instability",),
    },
    {
        "canonical": "ukraine",
        "display": "Ukraine",
        "type": "GEO_COUNTRY",
        "aliases": ("ukraine",),
        "themes": ("geopolitical-instability",),
    },
    {
        "canonical": "china",
        "display": "China",
        "type": "GEO_COUNTRY",
        "aliases": ("china", "trung quoc"),
        "themes": ("macro-risk",),
    },
    {
        "canonical": "united-states",
        "display": "United States",
        "type": "GEO_COUNTRY",
        "aliases": ("u.s.", "united states"),
        "themes": ("macro-risk",),
    },
)

_THEME_KEYWORDS: dict[str, tuple[str, ...]] = {
    "monetary-policy": ("lai suat", "rate cut", "rate hike", "interest rate", "nới lỏng", "that chat", "tariff"),
    "inflation": ("inflation", "lam phat", "cpi", "consumer price"),
    "geopolitical-instability": ("war", "conflict", "attack", "ceasefire", "sanction", "cang thang", "instability"),
    "earnings": ("earnings", "profit guidance", "quarter results", "ket qua kinh doanh", "loi nhuan"),
    "major-corporate-event": ("merger", "acquisition", "bankruptcy", "ipo", "investigation", "restructuring"),
    "energy-market": ("oil", "crude", "gia dau", "xang dau", "lng"),
    "safe-haven-flow": ("safe haven", "tru an", "defensive", "flight to safety"),
}


def _iter_keywords(tags: Iterable[str] | None, tickers: Iterable[str] | None) -> list[str]:
    values: list[str] = []
    for value in tags or ():
        if value:
            values.append(str(value))
    for ticker in tickers or ():
        if ticker:
            values.append(str(ticker))
    return values


def extract_entities_and_themes(
    *,
    title: str,
    summary: str | None = None,
    content: str | None = None,
    tags: Iterable[str] | None = None,
    tickers: Iterable[str] | None = None,
) -> dict[str, Any]:
    combined_parts = [title or "", summary or "", content or "", *(_iter_keywords(tags, tickers))]
    combined_text = _normalize_text(" ".join(part for part in combined_parts if part))

    entities: list[dict[str, Any]] = []
    entity_keys: list[str] = []
    themes: set[str] = set()

    for definition in _ENTITY_DEFINITIONS:
        aliases = definition["aliases"]
        if any(_contains_phrase(combined_text, alias) for alias in aliases):
            entities.append(
                {
                    "text": definition["display"],
                    "canonical": definition["canonical"],
                    "type": definition["type"],
                    "confidence": 0.95,
                }
            )
            entity_keys.append(definition["canonical"])
            themes.update(definition["themes"])

    for ticker in tickers or ():
        ticker_value = str(ticker).strip().upper()
        if ticker_value:
            entities.append(
                {
                    "text": ticker_value,
                    "canonical": ticker_value.lower(),
                    "type": "ORG_COMPANY",
                    "confidence": 0.9,
                }
            )
            entity_keys.append(ticker_value.lower())
            themes.add("company-specific")

    for theme, keywords in _THEME_KEYWORDS.items():
        if any(_contains_phrase(combined_text, keyword) for keyword in keywords):
            themes.add(theme)

    deduped_entities: list[dict[str, Any]] = []
    seen_entity_keys: set[str] = set()
    for entity in entities:
        canonical = entity["canonical"]
        if canonical in seen_entity_keys:
            continue
        seen_entity_keys.add(canonical)
        deduped_entities.append(entity)

    ordered_keys = sorted(seen_entity_keys)
    ordered_themes = sorted(themes)
    return {
        "entities": deduped_entities,
        "entity_keys": ordered_keys,
        "themes": ordered_themes,
        "primary_entity": ordered_keys[0] if ordered_keys else None,
        "primary_theme": ordered_themes[0] if ordered_themes else None,
    }
