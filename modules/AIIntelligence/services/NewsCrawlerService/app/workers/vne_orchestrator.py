"""
VNEconomy crawl orchestrator — manages the full crawl cycle.

Responsibilities
----------------
1. Iterate over configured VNEconomy sections (via VNE_CATEGORIES dict)
2. For each section, fetch up to CRAWL_MAX_PAGES listing pages
3. Collect all discovered article URLs (deduplicated)
4. Fan-out article-detail fetches bounded by AsyncRateLimiter
5. Return ArticleDetail results to the caller for persistence
"""

from __future__ import annotations

import asyncio
import logging
import uuid
from dataclasses import dataclass
from datetime import datetime
from typing import List, Optional, Set

from app.core.config import settings
from app.crawler.vneconomy_scraper import VneArticleDetail, VneListingItem, VNEconomyScraper
from app.crawler.rate_limiter import AsyncRateLimiter

logger = logging.getLogger(__name__)


@dataclass
class VneCrawlResult:
    """Summary of a completed VNEconomy crawl cycle."""
    job_id: uuid.UUID
    started_at: datetime
    finished_at: datetime
    status: str
    pages_crawled: int
    articles_found: int
    articles_new: int
    articles_failed: int
    categories_crawled: int
    error_message: Optional[str] = None


class VneCrawlOrchestrator:
    """
    Orchestrates the end-to-end crawl cycle for VNEconomy.
    
    Listing URL pattern: https://vneconomy.vn/{category_path}.htm?page={page}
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

    async def run_cycle(
        self,
        categories: Optional[dict[str, str]] = None,
        seen_urls: Optional[Set[str]] = None,
    ) -> VneCrawlResult:
        """
        Execute a full crawl cycle.

        Args:
            categories: Dict of {category_name: category_path} to crawl.
                        Defaults to settings.VNE_CATEGORIES.
            seen_urls: Set of already-known URLs (modified in-place).

        Returns:
            VneCrawlResult summary.
        """
        job_id = uuid.uuid4()
        started_at = datetime.utcnow()

        if categories is None:
            categories = dict(settings.VNE_CATEGORIES)

        if seen_urls is None:
            seen_urls = set()

        logger.info(
            "[VneCrawlJob %s] Starting crawl — categories=%s workers=%d",
            job_id, list(categories.keys()), self._max_workers,
        )

        pages_crawled = 0
        listing_items: List[VneListingItem] = []

        # ── Phase 1: Fetch listing pages for each category ────────────────────
        async with VNEconomyScraper() as scraper:
            for category_name, category_path in categories.items():
                for page in range(1, self._max_pages + 1):
                    async with self._limiter.throttle():
                        items = await scraper.fetch_listing_page(
                            category_name=category_name,
                            category_path=category_path,
                            page=page,
                        )
                    pages_crawled += 1
                    if not items:
                        logger.info(
                            "[VneCrawlJob %s] No items on category=%s page=%d — stopping pagination",
                            job_id, category_name, page,
                        )
                        break
                    listing_items.extend(items)
                    if len(listing_items) >= self._article_limit:
                        logger.info(
                            "[VneCrawlJob %s] Article limit %d reached", job_id, self._article_limit
                        )
                        break
                if len(listing_items) >= self._article_limit:
                    break

        articles_found = len(listing_items)
        logger.info("[VneCrawlJob %s] Discovered %d articles in listings", job_id, articles_found)

        # ── Phase 2: Fan-out article detail fetches ────────────────────────────
        new_items = [item for item in listing_items if item.url not in seen_urls]
        logger.info(
            "[VneCrawlJob %s] %d new articles to fetch (after in-memory dedup)",
            job_id, len(new_items),
        )

        articles_new = 0
        articles_failed = 0
        details: List[VneArticleDetail] = []

        async with VNEconomyScraper() as scraper:
            tasks = [
                self._fetch_with_limiter(scraper, item, seen_urls)
                for item in new_items
            ]
            results = await asyncio.gather(*tasks, return_exceptions=True)

        for result in results:
            if isinstance(result, Exception):
                articles_failed += 1
                logger.error("[VneCrawlJob %s] Article fetch error: %s", job_id, result)
            elif result is not None:
                details.append(result)
                articles_new += 1

        finished_at = datetime.utcnow()

        summary = VneCrawlResult(
            job_id=job_id,
            started_at=started_at,
            finished_at=finished_at,
            status="completed",
            pages_crawled=pages_crawled,
            articles_found=articles_found,
            articles_new=articles_new,
            articles_failed=articles_failed,
            categories_crawled=len(categories),
        )

        logger.info(
            "[VneCrawlJob %s] Cycle done — categories=%d pages=%d found=%d new=%d failed=%d elapsed=%.1fs",
            job_id,
            len(categories),
            pages_crawled,
            articles_found,
            articles_new,
            articles_failed,
            (finished_at - started_at).total_seconds(),
        )

        self.last_details = details
        return summary

    async def _fetch_with_limiter(
        self,
        scraper: VNEconomyScraper,
        item: VneListingItem,
        seen_urls: Set[str],
    ) -> Optional[VneArticleDetail]:
        """Fetch a single article detail with rate limiting."""
        if item.url in seen_urls:
            return None
        seen_urls.add(item.url)

        async with self._limiter.throttle():
            detail = await scraper.fetch_article_detail(
                item.url,
                category_name=item.category_name,
            )

        if detail is None:
            return None

        if not detail.summary and item.summary:
            detail.summary = item.summary
        if not detail.thumbnail_url and item.thumbnail_url:
            detail.thumbnail_url = item.thumbnail_url
        if not detail.published_at and item.published_at:
            detail.published_at = item.published_at

        return detail