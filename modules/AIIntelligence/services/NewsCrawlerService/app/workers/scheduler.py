"""
APScheduler-based crawl scheduler.

The scheduler runs inside the FastAPI process via the lifespan event.
It triggers ``crawl_and_persist`` on a fixed-interval basis.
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

logger = logging.getLogger(__name__)

# In-memory URL deduplication set shared across crawl cycles.
# Prevents re-fetching article detail pages within the same process lifetime.
_seen_urls: Set[str] = set()

# APScheduler instance (module singleton)
_scheduler: Optional[AsyncIOScheduler] = None


async def crawl_and_persist(trigger: str = "scheduler") -> None:
    """
    Run one crawl cycle and persist results to DB + file store.

    This function is the entry point for both scheduled and manual crawls.
    """
    from app.db.models import CrawledArticle
    from app.db.repositories import ArticleRepository, CrawlJobRepository
    from app.db.session import get_session_factory
    from app.storage.file_store import get_file_store

    logger.info("Starting crawl cycle (trigger=%s)", trigger)

    orchestrator = CrawlOrchestrator()
    result = await orchestrator.run_cycle(seen_urls=_seen_urls)

    details = getattr(orchestrator, "last_details", [])

    # ── Enrich Articles ───────────────────────────────────────────────────────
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

    # ── Persist to DB (if DATABASE_URL is configured) ─────────────────────────
    db_available = bool(settings.DATABASE_URL)
    file_available = settings.ENABLE_FILE_STORAGE

    articles_persisted = 0

    if db_available:
        try:
            factory = get_session_factory()
            async with factory() as session:
                article_repo = ArticleRepository(session)
                job_repo = CrawlJobRepository(session)

                # Create job record
                job = await job_repo.create(trigger=trigger)

                for detail in processed_details:
                    article = CrawledArticle(
                        id=uuid.uuid4(),
                        url=detail.url,
                        source="cafef",
                        title=detail.title,
                        summary=detail.summary,
                        content=detail.content,
                        author=detail.author,
                        published_at=detail.published_at,
                        crawled_at=datetime.utcnow(),
                        tickers=detail.tickers or [],
                        tags=detail.tags or [],
                        thumbnail_url=detail.thumbnail_url,
                        metadata_={
                            "crawl_job_id": str(result.job_id),
                        },
                    )

                    # Save file first so we can store the path in DB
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
                                "source": "cafef",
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
            logger.error("DB persistence error: %s", exc, exc_info=True)

    elif file_available:
        # DB not configured — file-only mode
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
                    "source": "cafef",
                })
                articles_persisted += 1
            except Exception as fe:
                logger.warning("File store error for %s: %s", detail.url, fe)

    else:
        logger.warning("No storage configured. Articles will only be logged.")
        for detail in processed_details:
            logger.info("Article: %s — tickers=%s", detail.title[:80], detail.tickers)
        articles_persisted = len(processed_details)

    logger.info(
        "Crawl cycle complete — persisted=%d / found=%d",
        articles_persisted, result.articles_found,
    )


def get_scheduler() -> AsyncIOScheduler:
    """Return the module-level APScheduler instance, creating it if needed."""
    global _scheduler
    if _scheduler is None:
        _scheduler = AsyncIOScheduler(timezone="Asia/Ho_Chi_Minh")
    return _scheduler


def start_scheduler() -> None:
    """Configure and start the crawl scheduler."""
    scheduler = get_scheduler()

    scheduler.add_job(
        crawl_and_persist,
        trigger=IntervalTrigger(seconds=settings.CRAWL_INTERVAL_SECONDS),
        id="cafef_crawl",
        name="CafeF News Crawl",
        replace_existing=True,
        kwargs={"trigger": "scheduler"},
    )

    scheduler.start()
    logger.info(
        "Crawl scheduler started — interval=%ds sections=%s workers=%d",
        settings.CRAWL_INTERVAL_SECONDS,
        settings.CAFEF_SECTIONS,
        settings.CRAWL_WORKERS,
    )


def stop_scheduler() -> None:
    """Gracefully stop the crawl scheduler."""
    global _scheduler
    if _scheduler and _scheduler.running:
        _scheduler.shutdown(wait=False)
        logger.info("Crawl scheduler stopped")
    _scheduler = None
