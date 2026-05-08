"""
CafeF HTML scraper — listing pages and article detail pages.

Targets:
  Listing (timeline): https://cafef.vn/timelinelist/{category_id}/{page}.chn
  Article           : https://cafef.vn/<slug>.chn
  
Category ID mapping:
  chung-khoan: 18831, bat-dong-san: 18835, doanh-nghiep: 18836,
  ngan-hang: 18834, smart-money: 1882020, tai-chinh-quoc-te: 18832,
  vi-mo: 18833, kinh-te-so: 188127, thi-truong: 18839
"""

from __future__ import annotations

import logging
import re
from dataclasses import dataclass, field
from datetime import datetime
from typing import List, Optional, Tuple
from urllib.parse import urljoin, urlparse

import httpx
from bs4 import BeautifulSoup, Tag

from app.core.config import settings
from app.crawler.ticker_extractor import (
    extract_tickers_from_tags,
    extract_tickers_from_text,
    extract_tickers_from_url,
    merge_tickers,
)

logger = logging.getLogger(__name__)

# ── Date parsing helpers ───────────────────────────────────────────────────────
_RE_DATE_FULL = re.compile(
    r"(\d{1,2})[/-](\d{1,2})[/-](\d{4})\s*(\d{1,2}):(\d{2})"
)
_RE_DATE_SHORT = re.compile(r"(\d{1,2})[/-](\d{1,2})[/-](\d{4})")
_RE_TIME_AGO_MINUTES = re.compile(r"(\d+)\s*phút")
_RE_TIME_AGO_HOURS = re.compile(r"(\d+)\s*giờ")

_MONTH_MAP = {
    "tháng 1": 1, "tháng 2": 2, "tháng 3": 3, "tháng 4": 4,
    "tháng 5": 5, "tháng 6": 6, "tháng 7": 7, "tháng 8": 8,
    "tháng 9": 9, "tháng 10": 10, "tháng 11": 11, "tháng 12": 12,
}


def _parse_vietnamese_date(raw: str) -> Optional[datetime]:
    """Best-effort parse of Vietnamese date strings from CafeF."""
    if not raw:
        return None
    raw = raw.strip()

    # "DD/MM/YYYY HH:MM"
    m = _RE_DATE_FULL.search(raw)
    if m:
        try:
            return datetime(
                int(m.group(3)), int(m.group(2)), int(m.group(1)),
                int(m.group(4)), int(m.group(5)),
            )
        except ValueError:
            pass

    # "DD/MM/YYYY"
    m = _RE_DATE_SHORT.search(raw)
    if m:
        try:
            return datetime(int(m.group(3)), int(m.group(2)), int(m.group(1)))
        except ValueError:
            pass

    # Relative: "X phút trước" / "X giờ trước"
    now = datetime.utcnow()
    m = _RE_TIME_AGO_MINUTES.search(raw)
    if m:
        from datetime import timedelta
        return now - timedelta(minutes=int(m.group(1)))
    m = _RE_TIME_AGO_HOURS.search(raw)
    if m:
        from datetime import timedelta
        return now - timedelta(hours=int(m.group(1)))

    return None


# ── Data classes ───────────────────────────────────────────────────────────────

@dataclass
class ListingItem:
    """A single item discovered on a CafeF listing/category page."""
    url: str
    title: str
    summary: Optional[str] = None
    thumbnail_url: Optional[str] = None
    raw_date: Optional[str] = None
    published_at: Optional[datetime] = None
    category_id: Optional[int] = None
    category_name: Optional[str] = None


@dataclass
class ArticleDetail:
    """Full content scraped from a CafeF article detail page."""
    url: str
    title: str
    content: str
    summary: Optional[str] = None
    author: Optional[str] = None
    source: Optional[str] = None
    published_at: Optional[datetime] = None
    thumbnail_url: Optional[str] = None
    tags: List[str] = field(default_factory=list)
    tickers: List[str] = field(default_factory=list)
    category_id: Optional[int] = None
    category_name: Optional[str] = None
    raw_html: Optional[str] = None


# ── HTTP client factory ────────────────────────────────────────────────────────

def _build_http_client() -> httpx.AsyncClient:
    headers = {
        "User-Agent": settings.USER_AGENT,
        "Accept-Language": "vi-VN,vi;q=0.9,en-US;q=0.8,en;q=0.7",
        "Accept": "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
        "Referer": settings.CAFEF_BASE_URL,
    }
    return httpx.AsyncClient(
        headers=headers,
        timeout=settings.CRAWL_REQUEST_TIMEOUT_SECONDS,
        follow_redirects=True,
        verify=False,  # CafeF occasionally has cert issues
    )


# ── Scraper class ──────────────────────────────────────────────────────────────

class CafeFScraper:
    """
    Async scraper for cafef.vn.

    Responsibilities
    ----------------
    * Fetch listing pages via timelinelist API and extract article URLs + metadata
    * Fetch individual article detail pages
    * Extract Vietnamese stock tickers from all available signals
    """

    def __init__(self) -> None:
        self._client: Optional[httpx.AsyncClient] = None

    async def __aenter__(self) -> "CafeFScraper":
        self._client = _build_http_client()
        return self

    async def __aexit__(self, *_) -> None:
        if self._client:
            await self._client.aclose()
            self._client = None

    # ── Listing page (timelinelist API) ───────────────────────────────────────

    def _listing_url(self, category_id: int, page: int) -> str:
        """
        Build the URL for a category listing page using the timelinelist API.
        
        Pattern: https://cafef.vn/timelinelist/{category_id}/{page}.chn
        """
        return f"{settings.CAFEF_BASE_URL}/timelinelist/{category_id}/{page}.chn"

    async def fetch_listing_page(
        self,
        category_id: int,
        category_name: str,
        page: int = 1,
    ) -> List[ListingItem]:
        """
        Fetch a category/listing page via the timelinelist API.

        Args:
            category_id: The numeric category ID (e.g. 18831 for chung-khoan)
            category_name: Human-readable category name (e.g. "chung-khoan")
            page: 1-indexed page number

        Returns:
            List of ListingItem discovered on that page
        """
        url = self._listing_url(category_id, page)
        logger.info("Fetching listing page: %s (category=%s, page=%d)", url, category_name, page)
        try:
            response = await self._client.get(url)
            response.raise_for_status()
        except httpx.HTTPError as exc:
            logger.error("HTTP error fetching listing %s: %s", url, exc)
            return []

        items = self._parse_listing_html(
            response.text,
            base_url=url,
            category_id=category_id,
            category_name=category_name,
        )
        
        # If the timelinelist returns an empty page (no items), stop pagination
        if not items:
            logger.info("Empty page for category=%s page=%d — end of pagination", category_name, page)

        return items

    def _parse_listing_html(
        self,
        html: str,
        base_url: str,
        category_id: Optional[int] = None,
        category_name: Optional[str] = None,
    ) -> List[ListingItem]:
        """Parse article cards from CafeF listing/category HTML."""
        soup = BeautifulSoup(html, "lxml")
        items: List[ListingItem] = []

        # Primary selector: .tlitem (main news list cards — used by timelinelist)
        cards = soup.select(".tlitem")

        # Fallback: .list-news li, .newsList li
        if not cards:
            cards = soup.select(".list-news li, .newsList li, article.item")

        for card in cards:
            item = self._parse_listing_card(card, base_url)
            if item:
                item.category_id = category_id
                item.category_name = category_name
                items.append(item)

        logger.debug("Found %d articles on listing page %s", len(items), base_url)
        return items

    def _parse_listing_card(self, card: Tag, base_url: str) -> Optional[ListingItem]:
        """Extract fields from a single listing card element."""
        # Title + URL
        title_el = (
            card.select_one("h3 a")
            or card.select_one("h2 a")
            or card.select_one(".title a")
            or card.select_one("a[title]")
        )
        if not title_el:
            return None

        href = title_el.get("href", "")
        if not href or href.startswith("javascript"):
            return None

        # Normalise URL
        if href.startswith("http"):
            article_url = href
        else:
            article_url = urljoin(settings.CAFEF_BASE_URL, href)

        # Only include CafeF domain articles
        if "cafef.vn" not in article_url:
            return None

        title = title_el.get_text(strip=True)
        if not title:
            return None

        # Summary / excerpt
        summary_el = card.select_one(".sapo") or card.select_one(".desc") or card.select_one("p")
        summary = summary_el.get_text(strip=True) if summary_el else None

        # Thumbnail
        img_el = card.select_one("img")
        thumbnail = None
        if img_el:
            thumbnail = img_el.get("src") or img_el.get("data-src") or img_el.get("data-original")
            if thumbnail and not thumbnail.startswith("http"):
                thumbnail = urljoin(settings.CAFEF_BASE_URL, thumbnail)

        # Date
        date_el = (
            card.select_one(".time-ago")
            or card.select_one(".date")
            or card.select_one("time")
            or card.select_one(".time")
        )
        raw_date = date_el.get_text(strip=True) if date_el else None
        published_at = _parse_vietnamese_date(raw_date) if raw_date else None

        return ListingItem(
            url=article_url,
            title=title,
            summary=summary,
            thumbnail_url=thumbnail,
            raw_date=raw_date,
            published_at=published_at,
        )

    # ── Article detail page ────────────────────────────────────────────────────

    async def fetch_article_detail(
        self,
        url: str,
        category_id: Optional[int] = None,
        category_name: Optional[str] = None,
    ) -> Optional[ArticleDetail]:
        """
        Fetch and parse a single article detail page.

        Args:
            url: Full article URL
            category_id: Optional category ID to attach to the result
            category_name: Optional category name to attach to the result

        Returns:
            ArticleDetail or None on failure
        """
        logger.info("Fetching article: %s", url)
        try:
            response = await self._client.get(url)
            response.raise_for_status()
        except httpx.HTTPError as exc:
            logger.error("HTTP error fetching article %s: %s", url, exc)
            return None

        html = response.text
        
        # Quick check for non-article pages (video, infographic, etc.)
        if self._is_non_article_page(html, url):
            logger.info("Skipping non-article page: %s", url)
            return None

        detail = self._parse_article_html(html, url)
        if detail:
            detail.category_id = category_id
            detail.category_name = category_name
            if settings.SAVE_RAW_HTML:
                detail.raw_html = html
        return detail

    def _is_non_article_page(self, html: str, url: str) -> bool:
        """
        Detect if a page is a non-article page (video, infographic, etc.)
        that should not be treated as a regular news article.
        """
        soup = BeautifulSoup(html, "lxml")
        
        # Video pages
        if "video" in url.lower():
            # Check for video-specific elements
            video_el = soup.select_one("video, .video-player, iframe[src*='youtube'], iframe[src*='video']")
            if video_el and not soup.select_one("div#mainContent, div.detail-content"):
                return True
        
        # No title means not an article
        title_el = (
            soup.select_one("h1.title")
            or soup.select_one("h1.detail-title")
            or soup.select_one("h1")
        )
        if not title_el:
            return True
        
        # No content container means not a text article
        content_el = (
            soup.select_one("div#mainContent")
            or soup.select_one("div.detail-content")
            or soup.select_one("div#detail-content")
            or soup.select_one("div.article-body")
            or soup.select_one("article")
            or soup.select_one("div[itemprop='articleBody']")
            or soup.select_one("div.c-content")
        )
        if not content_el:
            return True
            
        return False

    def _parse_article_html(self, html: str, url: str) -> Optional[ArticleDetail]:
        """Parse article content from CafeF detail page HTML."""
        soup = BeautifulSoup(html, "lxml")

        # ── Title ──────────────────────────────────────────────────────────────
        title_el = (
            soup.select_one("h1.title")
            or soup.select_one("h1.detail-title")
            or soup.select_one("h1")
        )
        if not title_el:
            logger.warning("No title found for %s", url)
            return None
        title = title_el.get_text(strip=True)

        # ── Summary / sapo ─────────────────────────────────────────────────────
        sapo_el = (
            soup.select_one("h2.sapo")
            or soup.select_one(".sapo")
            or soup.select_one(".detail-sapo")
        )
        summary = sapo_el.get_text(strip=True) if sapo_el else None

        # ── Content ────────────────────────────────────────────────────────────
        content_el = (
            soup.select_one("div#mainContent")
            or soup.select_one("div.detail-content")
            or soup.select_one("div#detail-content")
            or soup.select_one("div.article-body")
            or soup.select_one("article")
            or soup.select_one("div[itemprop='articleBody']")
            or soup.select_one("div.c-content")
        )
        if content_el:
            # Remove script / style / ad tags
            for tag in content_el.select(
                "script, style, .ads, .quangcao, iframe, .box-tin-lien-quan, "
                ".related-news, .box-related, .article-relate, .news-other, "
                ".box-read-more, .view-more-box, .news-tag"
            ):
                tag.decompose()
            content = content_el.get_text(separator="\n", strip=True)
        else:
            content = ""

        if not content:
            logger.warning("No content found for %s", url)
            return None

        # ── Author ─────────────────────────────────────────────────────────────
        author_el = (
            soup.select_one(".author")
            or soup.select_one("p.author")
            or soup.select_one(".detail-author")
            or soup.select_one("span.author")
            or soup.select_one("[itemprop='author']")
        )
        author = author_el.get_text(strip=True) if author_el else None

        # ── Source (Nguồn) ─────────────────────────────────────────────────────
        source_el = (
            soup.select_one(".source")
            or soup.select_one("span.source")
            or soup.select_one(".detail-source")
            or soup.select_one("[itemprop='publisher']")
        )
        source = source_el.get_text(strip=True) if source_el else None

        # ── Published date ─────────────────────────────────────────────────────
        date_el = (
            soup.select_one("span.date-time")
            or soup.select_one("span.time")
            or soup.select_one(".detail-time")
            or soup.select_one("time")
            or soup.select_one(".date")
            or soup.select_one("[itemprop='datePublished']")
        )
        raw_date = date_el.get("datetime") or date_el.get_text(strip=True) if date_el else None
        published_at = _parse_vietnamese_date(raw_date) if raw_date else None

        # ── Thumbnail ──────────────────────────────────────────────────────────
        og_image = soup.select_one('meta[property="og:image"]')
        thumbnail = og_image.get("content") if og_image else None
        if not thumbnail:
            first_img = (content_el or soup).select_one("img")
            if first_img:
                thumbnail = first_img.get("src") or first_img.get("data-src")

        # ── Tags ───────────────────────────────────────────────────────────────
        tag_els = soup.select(
            "div.tag a, div.hashtags a, .detail-tag a, .tags a, "
            ".box-tags a, .article-tags a"
        )
        tags = [t.get_text(strip=True) for t in tag_els if t.get_text(strip=True)]

        # ── Ticker extraction ──────────────────────────────────────────────────
        combined_text = f"{title} {summary or ''} {content}"
        tickers_text = extract_tickers_from_text(combined_text)
        tickers_url = extract_tickers_from_url(url)
        tickers_tags = extract_tickers_from_tags(tags)

        # Also scan for ticker-data URLs within article anchor tags
        for a_tag in soup.select("a[href*='/du-lieu/']"):
            href = a_tag.get("href", "")
            tickers_url.extend(extract_tickers_from_url(href))

        tickers = merge_tickers(tickers_text, tickers_url, tickers_tags)

        return ArticleDetail(
            url=url,
            title=title,
            summary=summary,
            content=content,
            author=author,
            source=source,
            published_at=published_at,
            thumbnail_url=thumbnail,
            tags=tags,
            tickers=tickers,
        )