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
# Pattern 1: (mã HPG), (mã: HPG), (mã CK: HPG), (mã chứng khoán HPG)
_RE_PARENTHETICAL = re.compile(
    r"\((?:mã\s*(?:CK|chứng\s*khoán)?[:\s]*)([A-Z0-9]{2,5})\)",
    re.IGNORECASE | re.UNICODE,
)

# Pattern 2: URL slug /du-lieu/{exchange}/{TICKER}-...
_RE_URL_SLUG = re.compile(
    r"/du-lieu/(?:hose|hnx|upcom)/([A-Z0-9]{2,5})(?:[-/]|$)",
    re.IGNORECASE,
)

# Pattern 3: "cổ phiếu XYZ", "mã XYZ", "CK XYZ"
_RE_PREFIXED = re.compile(
    r"(?:cổ\s*phiếu|mã(?: chứng khoán| CK)?|chứng khoán)\s+([A-Z0-9]{2,5})(?!\w)",
    re.IGNORECASE | re.UNICODE,
)

# Pattern 4: standalone ALL-CAPS 2-5 char token that looks like a ticker
_RE_STANDALONE = re.compile(r"^([A-Z0-9]{2,5})$")

# Blacklist common Vietnamese words and financial terms that are all-caps abbreviations
_BLACKLIST: Set[str] = {
    "CEO", "CFO", "CTO", "IPO", "GDP", "CPI", "USD", "VND", "EUR", "JPY", "GOLD",
    "IMF", "WTO", "FDI", "FII", "ETF", "NAV", "P/E", "ROE", "ROA", "EPS", "ROIC",
    "VN", "TP", "HCM", "HN", "VN30", "VN100", "HNX30", "UPCOM", "HOSE", "HNX",
    "VNINDEX", "HASTC", "OTC", "M&A", "ESG", "AI", "IT", "TECH", "CORE",
    "TV", "PR", "VIP", "LOT", "SKU", "API", "URL", "HTTP", "HTTPS", "JSON",
    "MSCI", "FTSE", "FED", "ECB", "SBV", "VSD", "SSC", "HĐQT", "ĐHĐCĐ", "CBTT",
    "BCTC", "KQKD", "SXKD", "TNHH", "CP", "TCT", "NHNN", "NĐT", "F0",
}


def extract_tickers_from_text(text: str) -> List[str]:
    """
    Extract Vietnamese stock ticker codes from free text.

    Args:
        text: Article title, summary, or body text.

    Returns:
        Deduplicated list of uppercase ticker codes.
    """
    if not text:
        return []
        
    found: Set[str] = set()

    for match in _RE_PARENTHETICAL.finditer(text):
        code = match.group(1).upper()
        if code not in _BLACKLIST and len(code) >= 3: # VN tickers are mostly 3 chars
            found.add(code)

    for match in _RE_PREFIXED.finditer(text):
        code = match.group(1).upper()
        if code not in _BLACKLIST and len(code) >= 3:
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
