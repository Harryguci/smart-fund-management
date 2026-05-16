"""
APScheduler-based crawl scheduler.

The scheduler runs inside the FastAPI process via the lifespan event.
It triggers ``crawl_and_persist`` on a fixed-interval basis for both
CafeF and VNEconomy sources.
"""

from __future__ import annotations

import asyncio
import logging
import uuid
from datetime import datetime
from typing import Optional, Set

from apscheduler.schedulers.asyncio import AsyncIOScheduler
from apscheduler.triggers.interval import IntervalTrigger

from app.core.config import settings
from app.workers.orchestrator import CrawlOrchestrator
from app.workers.vne_orchestrator import VneCrawlOrchestrator

logger = logging.getLogger(__name__)

# In-memory URL deduplication sets shared across crawl cycles.
_seen_urls_cafef: Set[str] = set()
_seen_urls_vne: Set[str] = set()

# APScheduler instance (module singleton)
_scheduler: Optional[AsyncIOScheduler] = None


async def _persist_articles(
    details: list,
    source: str,
    job_id: uuid.UUID,
    result,
    trigger: str,
) -> int:
    """
    Persist crawled articles to DB + file store.
    
    Args:
        details: List of article detail objects (CafeF or VNEconomy)
        source: Source name ("cafef" or "vneconomy")
        job_id: Crawl job UUID
        result: CrawlResult or VneCrawlResult
        trigger: Trigger type
        
    Returns:
        Number of articles persisted
    """
    from app.db.models import CrawledArticle
    from app.db.repositories import ArticleRepository, CrawlJobRepository
    from app.db.session import get_session_factory
    from app.storage.file_store import get_file_store
    from app.processing.processor import NewsProcessor

    processor = NewsProcessor()

    async def enrich_one(detail):
        try:
            return await processor.process_article(detail)
        except Exception as pe:
            logger.warning("Processing error for %s: %s", detail.url, pe)
            return detail

    enrich_tasks = [enrich_one(d) for d in details]
    processed_details = await asyncio.gather(*enrich_tasks)

    db_available = bool(settings.DATABASE_URL)
    file_available = settings.ENABLE_FILE_STORAGE
    articles_persisted = 0

    if db_available:
        try:
            factory = get_session_factory()
            async with factory() as session:
                article_repo = ArticleRepository(session)
                job_repo = CrawlJobRepository(session)

                job = await job_repo.create(trigger=trigger)

                for detail in processed_details:
                    meta = {
                        "crawl_job_id": str(job_id),
                        "source": source,
                    }
                    detail_metadata = dict(getattr(detail, "metadata", {}) or {})
                    if hasattr(detail, "category_id") and detail.category_id is not None:
                        meta["category_id"] = detail.category_id
                    if hasattr(detail, "category_name") and detail.category_name:
                        meta["category_name"] = detail.category_name
                    if hasattr(detail, "source") and detail.source:
                        meta["source_detail"] = detail.source
                    meta.update(detail_metadata)

                    article = CrawledArticle(
                        id=uuid.uuid4(),
                        url=detail.url,
                        source=source,
                        title=detail.title,
                        summary=detail.summary,
                        content=detail.content,
                        author=detail.author,
                        published_at=detail.published_at,
                        crawled_at=datetime.utcnow(),
                        tickers=detail.tickers or [],
                        tags=detail.tags or [],
                        thumbnail_url=detail.thumbnail_url,
                        metadata_=meta,
                    )

                    file_path = None
                    if file_available:
                        try:
                            file_store = get_file_store()
                            file_path = file_store.save({
                                "url": detail.url,
                                "title": detail.title,
                                "summary": detail.summary,
                                "content": detail.content,
                                "author": detail.author,
                                "published_at": detail.published_at.isoformat() if detail.published_at else None,
                                "crawled_at": article.crawled_at.isoformat(),
                                "tickers": detail.tickers,
                                "tags": detail.tags,
                                "thumbnail_url": detail.thumbnail_url,
                                "source": source,
                                "category_id": meta.get("category_id"),
                                "category_name": meta.get("category_name"),
                                "metadata": meta,
                            })
                            article.file_path = file_path
                        except Exception as fe:
                            logger.warning("File store error for %s: %s", detail.url, fe)

                    inserted = await article_repo.upsert(article)
                    if inserted:
                        articles_persisted += 1

                await job_repo.finish(
                    job_id=job.id,
                    status="completed",
                    pages_crawled=result.pages_crawled,
                    articles_found=result.articles_found,
                    articles_new=articles_persisted,
                    articles_failed=result.articles_failed,
                )
                await session.commit()

        except Exception as exc:
            logger.error("DB persistence error (%s): %s", source, exc, exc_info=True)

    elif file_available:
        file_store = get_file_store()
        for detail in processed_details:
            try:
                file_store.save({
                    "url": detail.url,
                    "title": detail.title,
                    "summary": detail.summary,
                    "content": detail.content,
                    "author": detail.author,
                    "published_at": detail.published_at.isoformat() if detail.published_at else None,
                    "crawled_at": datetime.utcnow().isoformat(),
                    "tickers": detail.tickers,
                    "tags": detail.tags,
                    "thumbnail_url": detail.thumbnail_url,
                    "source": source,
                    "category_id": getattr(detail, "category_id", None),
                    "category_name": getattr(detail, "category_name", None),
                    "metadata": dict(getattr(detail, "metadata", {}) or {}),
                })
                articles_persisted += 1
            except Exception as fe:
                logger.warning("File store error for %s: %s", detail.url, fe)
    else:
        logger.warning("No storage configured. Articles will only be logged.")
        for detail in processed_details:
            logger.info("[%s] Article: %s — tickers=%s", source, detail.title[:80], detail.tickers)
        articles_persisted = len(processed_details)

    return articles_persisted


async def crawl_and_persist(trigger: str = "scheduler") -> None:
    """
    Run one crawl cycle for CafeF and persist results.
    """
    logger.info("Starting CafeF crawl cycle (trigger=%s)", trigger)

    orchestrator = CrawlOrchestrator()
    result = await orchestrator.run_cycle(seen_urls=_seen_urls_cafef)
    details = getattr(orchestrator, "last_details", [])

    if details:
        persisted = await _persist_articles(details, "cafef", result.job_id, result, trigger)
        logger.info(
            "CafeF crawl complete — persisted=%d / found=%d",
            persisted, result.articles_found,
        )
    else:
        logger.info("CafeF crawl complete — no new articles found")


async def vne_crawl_and_persist(trigger: str = "scheduler") -> None:
    """
    Run one crawl cycle for VNEconomy and persist results.
    """
    logger.info("Starting VNEconomy crawl cycle (trigger=%s)", trigger)

    orchestrator = VneCrawlOrchestrator()
    result = await orchestrator.run_cycle(seen_urls=_seen_urls_vne)
    details = getattr(orchestrator, "last_details", [])

    if details:
        persisted = await _persist_articles(details, "vneconomy", result.job_id, result, trigger)
        logger.info(
            "VNEconomy crawl complete — persisted=%d / found=%d",
            persisted, result.articles_found,
        )
    else:
        logger.info("VNEconomy crawl complete — no new articles found")


def get_scheduler() -> AsyncIOScheduler:
    """Return the module-level APScheduler instance, creating it if needed."""
    global _scheduler
    if _scheduler is None:
        _scheduler = AsyncIOScheduler(timezone="Asia/Ho_Chi_Minh")
    return _scheduler


def start_scheduler() -> None:
    """Configure and start the crawl scheduler for both sources."""
    scheduler = get_scheduler()

    # CafeF crawl job
    scheduler.add_job(
        crawl_and_persist,
        trigger=IntervalTrigger(seconds=settings.CRAWL_INTERVAL_SECONDS),
        id="cafef_crawl",
        name="CafeF News Crawl",
        replace_existing=True,
        kwargs={"trigger": "scheduler"},
    )

    # VNEconomy crawl job (offset by half the interval to spread load)
    vne_interval = max(settings.CRAWL_INTERVAL_SECONDS, 60)
    scheduler.add_job(
        vne_crawl_and_persist,
        trigger=IntervalTrigger(seconds=vne_interval),
        id="vne_crawl",
        name="VNEconomy News Crawl",
        replace_existing=True,
        kwargs={"trigger": "scheduler"},
    )

    scheduler.start()
    logger.info(
        "Crawl scheduler started — cafef_categories=%d vne_categories=%d workers=%d interval=%ds",
        len(settings.CAFEF_CATEGORIES),
        len(settings.VNE_CATEGORIES),
        settings.CRAWL_WORKERS,
        settings.CRAWL_INTERVAL_SECONDS,
    )


def stop_scheduler() -> None:
    """Gracefully stop the crawl scheduler."""
    global _scheduler
    if _scheduler and _scheduler.running:
        _scheduler.shutdown(wait=False)
        logger.info("Crawl scheduler stopped")
    _scheduler = None
