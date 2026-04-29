"""
Vietnamese stock ticker extraction utilities.

Tickers appear in CafeF content via several patterns:
  1. Parenthetical:  "(mã HPG)", "(mã: VNM)", "(HPG)"
  2. URL slug:       /du-lieu/hose/HPG-123 → "HPG"
  3. Anchor text:    "cổ phiếu HPG" with known 2-5 char uppercase codes
  4. Tag text:       "<a>HPG</a>" in tag/hashtag sections
"""

from __future__ import annotations

import re
from typing import List, Set

# ── Known Vietnamese stock exchanges ─────────────────────────────────────────
_EXCHANGES = {"hose", "hnx", "upcom"}

# ── Regex patterns ─────────────────────────────────────────────────────────────
# Pattern 1: (mã HPG), (mã: HPG), (mã CK: HPG)
_RE_PARENTHETICAL = re.compile(
    r"\((?:mã\s*(?:CK|chứng\s*khoán)?[:\s]*)([A-Z]{2,5})\)",
    re.IGNORECASE | re.UNICODE,
)

# Pattern 2: URL slug /du-lieu/{exchange}/{TICKER}-...
_RE_URL_SLUG = re.compile(
    r"/du-lieu/(?:hose|hnx|upcom)/([A-Z0-9]{2,5})(?:[-/]|$)",
    re.IGNORECASE,
)

# Pattern 3: "cổ phiếu XYZ" or "cố phiếu XYZ" (typo-tolerant)
_RE_CO_PHIEU = re.compile(
    r"cổ\s*phiếu\s+([A-Z]{2,5})(?!\w)",
    re.IGNORECASE | re.UNICODE,
)

# Pattern 4: standalone ALL-CAPS 2-5 char token that looks like a ticker
# Used only against known-ticker-like contexts (tags, anchors)
_RE_STANDALONE = re.compile(r"^([A-Z]{2,5})$")

# Blacklist common Vietnamese words that are all-caps abbreviations (not tickers)
_BLACKLIST: Set[str] = {
    "CEO", "CFO", "CTO", "IPO", "GDP", "CPI", "USD", "VND", "EUR",
    "IMF", "WTO", "FDI", "FII", "ETF", "NAV", "P/E", "ROE", "ROA",
    "EPS", "VN", "TP", "HCM", "HN", "VN30", "VN100", "HNX30",
    "VNINDEX", "HASTC", "OTC", "M&A", "ESG", "AI", "IT",
    "TV", "PR", "VIP", "LOT", "SKU", "API", "URL", "HTTP",
}


def extract_tickers_from_text(text: str) -> List[str]:
    """
    Extract Vietnamese stock ticker codes from free text.

    Args:
        text: Article title, summary, or body text.

    Returns:
        Deduplicated list of uppercase ticker codes.
    """
    found: Set[str] = set()

    for match in _RE_PARENTHETICAL.finditer(text):
        code = match.group(1).upper()
        if code not in _BLACKLIST:
            found.add(code)

    for match in _RE_CO_PHIEU.finditer(text):
        code = match.group(1).upper()
        if code not in _BLACKLIST:
            found.add(code)

    return sorted(found)


def extract_tickers_from_url(url: str) -> List[str]:
    """
    Extract ticker from a CafeF stock-data URL slug.

    E.g. https://cafef.vn/du-lieu/hose/HPG-110.chn → ["HPG"]
    """
    found: Set[str] = set()
    for match in _RE_URL_SLUG.finditer(url):
        code = match.group(1).upper()
        if code not in _BLACKLIST and len(code) >= 2:
            found.add(code)
    return sorted(found)


def extract_tickers_from_tags(tags: List[str]) -> List[str]:
    """
    Extract tickers from article tag/hashtag strings.

    Only keeps tags that look exactly like a 2-5 char uppercase ticker.
    """
    found: Set[str] = set()
    for tag in tags:
        cleaned = tag.strip().upper()
        if _RE_STANDALONE.match(cleaned) and cleaned not in _BLACKLIST:
            found.add(cleaned)
    return sorted(found)


def merge_tickers(*ticker_lists: List[str]) -> List[str]:
    """Merge and deduplicate multiple ticker lists."""
    combined: Set[str] = set()
    for lst in ticker_lists:
        combined.update(lst)
    return sorted(combined)
