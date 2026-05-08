"""
VNEconomy HTML scraper — listing pages and article detail pages.

Targets:
  Listing : https://vneconomy.vn/tai-chinh.htm?page={page_index}
  Article : https://vneconomy.vn/<slug>-<postid>.htm

Page pattern: Base URL: https://vneconomy.vn/{category_path}.htm?page={index}
  - Tài chính     : /tai-chinh
  - Kinh doanh    : /kinh-doanh
  - Chứng khoán   : /chung-khoan
  - Thế giới      : /the-gioi
  - Đầu tư        : /dau-tu
  - Bất động sản  : /bat-dong-san
  - Ngân hàng     : /ngan-hang
  - Doanh nghiệp  : /doanh-nghiep
  - Vĩ mô         : /vi-mo
"""

from __future__ import annotations

import logging
import re
from dataclasses import dataclass, field
from datetime import datetime
from typing import List, Optional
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
_RE_DATE_VNE = re.compile(
    r"(\d{1,2})[/-](\d{1,2})[/-](\d{4})\s*(\d{1,2}):(\d{2})"
)
_RE_DATE_VNE_SHORT = re.compile(r"(\d{1,2})[/-](\d{1,2})[/-](\d{4})")


def _parse_vne_date(raw: str) -> Optional[datetime]:
    """Parse VNEconomy date formats (typically DD/MM/YYYY HH:MM)."""
    if not raw:
        return None
    raw = raw.strip()

    m = _RE_DATE_VNE.search(raw)
    if m:
        try:
            return datetime(
                int(m.group(3)), int(m.group(2)), int(m.group(1)),
                int(m.group(4)), int(m.group(5)),
            )
        except ValueError:
            pass

    m = _RE_DATE_VNE_SHORT.search(raw)
    if m:
        try:
            return datetime(int(m.group(3)), int(m.group(2)), int(m.group(1)))
        except ValueError:
            pass

    return None


# ── Data classes ───────────────────────────────────────────────────────────────

@dataclass
class VneListingItem:
    """A single item discovered on a VNEconomy listing/category page."""
    url: str
    title: str
    summary: Optional[str] = None
    thumbnail_url: Optional[str] = None
    raw_date: Optional[str] = None
    published_at: Optional[datetime] = None
    category_name: Optional[str] = None


@dataclass
class VneArticleDetail:
    """Full content scraped from a VNEconomy article detail page."""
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
    category_name: Optional[str] = None
    raw_html: Optional[str] = None


# ── Category configuration ─────────────────────────────────────────────────────

VNE_CATEGORIES: dict[str, str] = {
    "tai-chinh": "tai-chinh",
    "kinh-doanh": "kinh-doanh",
    "chung-khoan": "chung-khoan",
    "the-gioi": "the-gioi",
    "dau-tu": "dau-tu",
    "bat-dong-san": "bat-dong-san",
    "ngan-hang": "ngan-hang",
    "doanh-nghiep": "doanh-nghiep",
    "vi-mo": "vi-mo",
}


# ── HTTP client factory ────────────────────────────────────────────────────────

def _build_http_client() -> httpx.AsyncClient:
    headers = {
        "User-Agent": settings.USER_AGENT,
        "Accept-Language": "vi-VN,vi;q=0.9,en-US;q=0.8,en;q=0.7",
        "Accept": "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
        "Referer": settings.VNE_BASE_URL,
    }
    return httpx.AsyncClient(
        headers=headers,
        timeout=settings.CRAWL_REQUEST_TIMEOUT_SECONDS,
        follow_redirects=True,
        verify=False,
    )


# ── Scraper class ──────────────────────────────────────────────────────────────

class VNEconomyScraper:
    """
    Async scraper for vneconomy.vn.

    Responsibilities
    ----------------
    * Fetch listing pages and extract article URLs + metadata
    * Fetch individual article detail pages
    * Extract Vietnamese stock tickers from all available signals
    """

    def __init__(self) -> None:
        self._client: Optional[httpx.AsyncClient] = None

    async def __aenter__(self) -> "VNEconomyScraper":
        self._client = _build_http_client()
        return self

    async def __aexit__(self, *_) -> None:
        if self._client:
            await self._client.aclose()
            self._client = None

    # ── Listing page ───────────────────────────────────────────────────────────

    def _listing_url(self, category_path: str, page: int) -> str:
        """
        Build URL for a category listing page.
        
        Pattern: https://vneconomy.vn/{category_path}.htm?page={page}
        """
        base = f"{settings.VNE_BASE_URL}/{category_path}.htm"
        if page <= 1:
            return base
        return f"{base}?page={page}"

    async def fetch_listing_page(
        self,
        category_name: str,
        category_path: str,
        page: int = 1,
    ) -> List[VneListingItem]:
        """
        Fetch a category/listing page.

        Args:
            category_name: Human-readable name (e.g. "chung-khoan")
            category_path: URL path segment (e.g. "chung-khoan")
            page: 1-indexed page number

        Returns:
            List of VneListingItem discovered on that page
        """
        url = self._listing_url(category_path, page)
        logger.info("Fetching VNE listing: %s (category=%s, page=%d)", url, category_name, page)
        try:
            response = await self._client.get(url)
            response.raise_for_status()
        except httpx.HTTPError as exc:
            logger.error("HTTP error fetching VNE listing %s: %s", url, exc)
            return []

        items = self._parse_listing_html(response.text, base_url=url, category_name=category_name)

        if not items:
            logger.info("Empty page for VNE category=%s page=%d — end of pagination", category_name, page)

        return items

    def _parse_listing_html(
        self,
        html: str,
        base_url: str,
        category_name: Optional[str] = None,
    ) -> List[VneListingItem]:
        """Parse article cards from VNEconomy listing HTML."""
        soup = BeautifulSoup(html, "lxml")
        items: List[VneListingItem] = []

        # VNEconomy uses .story, .news-item, article, .box-category-item
        cards = (
            soup.select("article.story")
            or soup.select(".news-item")
            or soup.select("article")
            or soup.select(".box-category-item")
            or soup.select(".list-news li")
        )

        for card in cards:
            item = self._parse_listing_card(card, base_url)
            if item:
                item.category_name = category_name
                items.append(item)

        logger.debug("Found %d articles on VNE listing page %s", len(items), base_url)
        return items

    def _parse_listing_card(self, card: Tag, base_url: str) -> Optional[VneListingItem]:
        """Extract fields from a single listing card element."""
        # Title + URL
        title_el = (
            card.select_one("h3 a")
            or card.select_one("h2 a")
            or card.select_one(".title a")
            or card.select_one("a[title]")
            or card.select_one("a")
        )
        if not title_el:
            return None

        href = title_el.get("href", "")
        if not href or href.startswith("javascript"):
            return None

        # Normalise URL
        article_url = href if href.startswith("http") else urljoin(settings.VNE_BASE_URL, href)

        # Only include VNEconomy domain articles
        if "vneconomy.vn" not in article_url:
            return None

        title = title_el.get_text(strip=True)
        if not title:
            return None

        # Summary / excerpt
        summary_el = (
            card.select_one(".sapo")
            or card.select_one(".desc")
            or card.select_one(".summary")
            or card.select_one("p.description")
            or card.select_one("p")
        )
        summary = summary_el.get_text(strip=True) if summary_el else None

        # Thumbnail
        img_el = card.select_one("img")
        thumbnail = None
        if img_el:
            thumbnail = (
                img_el.get("src")
                or img_el.get("data-src")
                or img_el.get("data-original")
                or img_el.get("lazy-src")
            )
            if thumbnail and not thumbnail.startswith("http"):
                thumbnail = urljoin(settings.VNE_BASE_URL, thumbnail)

        # Date
        date_el = (
            card.select_one(".time-ago")
            or card.select_one(".date")
            or card.select_one("time")
            or card.select_one(".time")
            or card.select_one("span.date")
        )
        raw_date = date_el.get("datetime") or date_el.get_text(strip=True) if date_el else None
        published_at = _parse_vne_date(raw_date) if raw_date else None

        return VneListingItem(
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
        category_name: Optional[str] = None,
    ) -> Optional[VneArticleDetail]:
        """
        Fetch and parse a single article detail page.

        Args:
            url: Full article URL
            category_name: Optional category name to attach to the result

        Returns:
            VneArticleDetail or None on failure
        """
        logger.info("Fetching VNE article: %s", url)
        try:
            response = await self._client.get(url)
            response.raise_for_status()
        except httpx.HTTPError as exc:
            logger.error("HTTP error fetching VNE article %s: %s", url, exc)
            return None

        html = response.text

        if self._is_non_article_page(html, url):
            logger.info("Skipping non-article VNE page: %s", url)
            return None

        detail = self._parse_article_html(html, url)
        if detail:
            detail.category_name = category_name
            if settings.SAVE_RAW_HTML:
                detail.raw_html = html
        return detail

    def _is_non_article_page(self, html: str, url: str) -> bool:
        """Detect non-article pages (video, infographic, etc.)."""
        soup = BeautifulSoup(html, "lxml")

        # Check for video
        if "video" in url.lower():
            video_el = soup.select_one("video, .video-player, iframe[src*='youtube']")
            if video_el and not soup.select_one("article.detail, .content-detail, .detail-content"):
                return True

        # Must have title
        title_el = soup.select_one("h1") or soup.select_one("h1.title")
        if not title_el:
            return True

        # Must have content container
        content_el = (
            soup.select_one("article.detail")
            or soup.select_one(".content-detail")
            or soup.select_one(".detail-content")
            or soup.select_one("#contentdetail")
            or soup.select_one(".article-body")
            or soup.select_one("article")
            or soup.select_one("[itemprop='articleBody']")
        )
        if not content_el:
            return True

        return False

    def _parse_article_html(self, html: str, url: str) -> Optional[VneArticleDetail]:
        """Parse article content from VNEconomy detail page HTML."""
        soup = BeautifulSoup(html, "lxml")

        # ── Title ──────────────────────────────────────────────────────────────
        title_el = (
            soup.select_one("h1.title")
            or soup.select_one("h1")
            or soup.select_one(".title")
        )
        if not title_el:
            logger.warning("No title found for VNE %s", url)
            return None
        title = title_el.get_text(strip=True)

        # ── Summary / sapo ─────────────────────────────────────────────────────
        sapo_el = (
            soup.select_one(".sapo")
            or soup.select_one(".description")
            or soup.select_one("h2.sapo")
            or soup.select_one("[itemprop='description']")
        )
        summary = sapo_el.get_text(strip=True) if sapo_el else None

        # ── Content ────────────────────────────────────────────────────────────
        content_el = (
            soup.select_one("article.detail")
            or soup.select_one(".content-detail")
            or soup.select_one(".detail-content")
            or soup.select_one("#contentdetail")
            or soup.select_one(".article-body")
            or soup.select_one("article")
            or soup.select_one("[itemprop='articleBody']")
        )
        if content_el:
            for tag in content_el.select(
                "script, style, .ads, .quangcao, iframe, "
                ".related-news, .box-related, .news-other, "
                ".box-read-more, .news-tag, .tags, .share-box"
            ):
                tag.decompose()
            content = content_el.get_text(separator="\n", strip=True)
        else:
            content = ""

        if not content:
            logger.warning("No content found for VNE %s", url)
            return None

        # ── Author ─────────────────────────────────────────────────────────────
        author_el = (
            soup.select_one(".author")
            or soup.select_one("p.author")
            or soup.select_one("[itemprop='author']")
            or soup.select_one(".author-name")
        )
        author = author_el.get_text(strip=True) if author_el else None

        # ── Source (Nguồn) ─────────────────────────────────────────────────────
        source_el = (
            soup.select_one(".source")
            or soup.select_one("span.source")
            or soup.select_one("[itemprop='publisher']")
        )
        source = source_el.get_text(strip=True) if source_el else None

        # ── Published date ─────────────────────────────────────────────────────
        date_el = (
            soup.select_one("time")
            or soup.select_one("span.date")
            or soup.select_one(".time")
            or soup.select_one("[itemprop='datePublished']")
            or soup.select_one(".date")
        )
        raw_date = date_el.get("datetime") or date_el.get_text(strip=True) if date_el else None
        published_at = _parse_vne_date(raw_date) if raw_date else None

        # ── Thumbnail ──────────────────────────────────────────────────────────
        og_image = soup.select_one('meta[property="og:image"]')
        thumbnail = og_image.get("content") if og_image else None
        if not thumbnail:
            first_img = (content_el or soup).select_one("img")
            if first_img:
                thumbnail = first_img.get("src") or first_img.get("data-src")

        # ── Tags ───────────────────────────────────────────────────────────────
        tag_els = soup.select(".tags a, .box-tags a, .tag-item a, [itemprop='keywords'] a")
        tags = [t.get_text(strip=True) for t in tag_els if t.get_text(strip=True)]

        # ── Ticker extraction ──────────────────────────────────────────────────
        combined_text = f"{title} {summary or ''} {content}"
        tickers_text = extract_tickers_from_text(combined_text)
        tickers_url = extract_tickers_from_url(url)
        tickers_tags = extract_tickers_from_tags(tags)
        tickers = merge_tickers(tickers_text, tickers_url, tickers_tags)

        return VneArticleDetail(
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