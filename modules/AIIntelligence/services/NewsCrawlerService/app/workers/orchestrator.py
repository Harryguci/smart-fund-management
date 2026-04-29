"""
Crawl orchestrator — manages the full crawl cycle.

Responsibilities
----------------
1. Iterate over configured CafeF sections
2. For each section, fetch up to CRAWL_MAX_PAGES listing pages
3. Collect all discovered article URLs (deduplicated)
4. Fan-out article-detail fetches bounded by AsyncRateLimiter
5. Persist each article to DB + file store
6. Record the CrawlJob result
"""

from __future__ import annotations

import asyncio
import logging
import uuid
from dataclasses import dataclass
from datetime import datetime
from typing import List, Optional, Set

from app.core.config import settings
from app.crawler.cafef_scraper import ArticleDetail, CafeFScraper, ListingItem
from app.crawler.rate_limiter import AsyncRateLimiter

logger = logging.getLogger(__name__)


@dataclass
class CrawlResult:
    """Summary of a completed crawl cycle."""
    job_id: uuid.UUID
    started_at: datetime
    finished_at: datetime
    status: str
    pages_crawled: int
    articles_found: int
    articles_new: int
    articles_failed: int
    error_message: Optional[str] = None


class CrawlOrchestrator:
    """
    Orchestrates the end-to-end crawl cycle.

    The orchestrator is intentionally storage-agnostic: it accepts
    optional callback coroutines for persistence so it can be used
    in tests without a real DB/filesystem.
    """

    def __init__(
        self,
        max_workers: int = settings.CRAWL_WORKERS,
        request_delay: float = settings.CRAWL_REQUEST_DELAY_SECONDS,
        max_pages: int = settings.CRAWL_MAX_PAGES,
        article_limit: int = settings.CRAWL_ARTICLE_LIMIT_PER_RUN,
    ) -> None:
        self._max_workers = max_workers
        self._max_pages = max_pages
        self._article_limit = article_limit
        self._limiter = AsyncRateLimiter(
            max_concurrent=max_workers,
            delay_seconds=request_delay,
        )

    # ── Public API ─────────────────────────────────────────────────────────────

    async def run_cycle(
        self,
        sections: Optional[List[str]] = None,
        seen_urls: Optional[Set[str]] = None,
    ) -> CrawlResult:
        """
        Execute a full crawl cycle.

        Args:
            sections: List of section paths to crawl. Defaults to
                      settings.CAFEF_SECTIONS (comma-separated).
            seen_urls: Set of already-known URLs (for in-memory dedup
                       when DB is not available). Modified in-place.

        Returns:
            CrawlResult summary.
        """
        job_id = uuid.uuid4()
        started_at = datetime.utcnow()

        if sections is None:
            sections = [s.strip() for s in settings.CAFEF_SECTIONS.split(",") if s.strip()]

        if seen_urls is None:
            seen_urls = set()

        logger.info(
            "[CrawlJob %s] Starting crawl — sections=%s workers=%d",
            job_id, sections, self._max_workers,
        )

        pages_crawled = 0
        listing_items: List[ListingItem] = []

        # ── Phase 1: Fetch listing pages ──────────────────────────────────────
        async with CafeFScraper() as scraper:
            for section in sections:
                for page in range(1, self._max_pages + 1):
                    async with self._limiter.throttle():
                        items = await scraper.fetch_listing_page(section, page)
                    pages_crawled += 1
                    if not items:
                        logger.info(
                            "[CrawlJob %s] No items on section=%s page=%d — stopping pagination",
                            job_id, section, page,
                        )
                        break
                    listing_items.extend(items)
                    if len(listing_items) >= self._article_limit:
                        logger.info(
                            "[CrawlJob %s] Article limit %d reached", job_id, self._article_limit
                        )
                        break

        articles_found = len(listing_items)
        logger.info("[CrawlJob %s] Discovered %d articles in listings", job_id, articles_found)

        # ── Phase 2: Fan-out article detail fetches ────────────────────────────
        new_items = [item for item in listing_items if item.url not in seen_urls]
        logger.info(
            "[CrawlJob %s] %d new articles to fetch (after in-memory dedup)",
            job_id, len(new_items),
        )

        articles_new = 0
        articles_failed = 0
        details: List[ArticleDetail] = []

        async with CafeFScraper() as scraper:
            tasks = [
                self._fetch_with_limiter(scraper, item, seen_urls)
                for item in new_items
            ]
            results = await asyncio.gather(*tasks, return_exceptions=True)

        for result in results:
            if isinstance(result, Exception):
                articles_failed += 1
                logger.error("[CrawlJob %s] Article fetch error: %s", job_id, result)
            elif result is not None:
                details.append(result)
                articles_new += 1

        finished_at = datetime.utcnow()

        summary = CrawlResult(
            job_id=job_id,
            started_at=started_at,
            finished_at=finished_at,
            status="completed",
            pages_crawled=pages_crawled,
            articles_found=articles_found,
            articles_new=articles_new,
            articles_failed=articles_failed,
        )

        logger.info(
            "[CrawlJob %s] Cycle done — pages=%d found=%d new=%d failed=%d elapsed=%.1fs",
            job_id,
            pages_crawled,
            articles_found,
            articles_new,
            articles_failed,
            (finished_at - started_at).total_seconds(),
        )

        # Store on the instance so callers can retrieve parsed articles
        self.last_details = details

        return summary

    async def _fetch_with_limiter(
        self,
        scraper: CafeFScraper,
        item: ListingItem,
        seen_urls: Set[str],
    ) -> Optional[ArticleDetail]:
        """Fetch a single article detail with rate limiting."""
        if item.url in seen_urls:
            return None
        seen_urls.add(item.url)

        async with self._limiter.throttle():
            detail = await scraper.fetch_article_detail(item.url)

        if detail is None:
            return None

        # Backfill summary from listing card if article page didn't have one
        if not detail.summary and item.summary:
            detail.summary = item.summary

        # Backfill thumbnail
        if not detail.thumbnail_url and item.thumbnail_url:
            detail.thumbnail_url = item.thumbnail_url

        # Backfill date
        if not detail.published_at and item.published_at:
            detail.published_at = item.published_at

        return detail
