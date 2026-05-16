"""Repository layer — CRUD operations for crawled articles and crawl jobs."""

from __future__ import annotations

import logging
import uuid
from datetime import datetime
from typing import List, Optional, Sequence

from sqlalchemy import and_, select, update, func
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import CrawlJob, CrawledArticle

logger = logging.getLogger(__name__)


class ArticleRepository:
    """Async repository for CrawledArticle."""

    def __init__(self, session: AsyncSession) -> None:
        self._session = session

    async def upsert(self, article: CrawledArticle) -> bool:
        """
        Insert article or skip if URL already exists (deduplication).

        Returns:
            True if a new row was inserted, False if already existed.
        """
        stmt = (
            pg_insert(CrawledArticle)
            .values(
                id=article.id,
                url=article.url,
                source=article.source,
                title=article.title,
                summary=article.summary,
                content=article.content,
                author=article.author,
                published_at=article.published_at,
                crawled_at=article.crawled_at,
                tickers=article.tickers,
                tags=article.tags,
                thumbnail_url=article.thumbnail_url,
                file_path=article.file_path,
                metadata_=article.metadata_,
            )
            .on_conflict_do_nothing(index_elements=["url"])
        )
        result = await self._session.execute(stmt)
        inserted = result.rowcount > 0
        logger.debug("Article upsert url=%s inserted=%s", article.url, inserted)
        return inserted

    async def url_exists(self, url: str) -> bool:
        """Check if an article with the given URL already exists."""
        result = await self._session.execute(
            select(func.count()).where(CrawledArticle.url == url)
        )
        return (result.scalar() or 0) > 0

    async def get_by_id(self, article_id: uuid.UUID) -> Optional[CrawledArticle]:
        result = await self._session.execute(
            select(CrawledArticle).where(CrawledArticle.id == article_id)
        )
        return result.scalar_one_or_none()

    async def list_articles(
        self,
        ticker: Optional[str] = None,
        entity: Optional[str] = None,
        theme: Optional[str] = None,
        source: Optional[str] = None,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
        keyword: Optional[str] = None,
        limit: int = 50,
        offset: int = 0,
    ) -> Sequence[CrawledArticle]:
        """Flexible article listing with optional filters."""
        stmt = select(CrawledArticle).order_by(CrawledArticle.published_at.desc().nulls_last())

        if ticker:
            stmt = stmt.where(CrawledArticle.tickers.any(ticker.upper()))
        if entity:
            stmt = stmt.where(CrawledArticle.metadata_["entity_keys"].contains([entity.strip().lower()]))
        if theme:
            stmt = stmt.where(CrawledArticle.metadata_["themes"].contains([theme.strip().lower()]))
        if source:
            stmt = stmt.where(CrawledArticle.source == source)
        if from_date:
            stmt = stmt.where(CrawledArticle.published_at >= from_date)
        if to_date:
            stmt = stmt.where(CrawledArticle.published_at <= to_date)
        if keyword:
            kw = f"%{keyword}%"
            stmt = stmt.where(
                CrawledArticle.title.ilike(kw) | CrawledArticle.content.ilike(kw)
            )

        stmt = stmt.limit(limit).offset(offset)
        result = await self._session.execute(stmt)
        return result.scalars().all()

    async def count_articles(
        self,
        ticker: Optional[str] = None,
        entity: Optional[str] = None,
        theme: Optional[str] = None,
        source: Optional[str] = None,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
        keyword: Optional[str] = None,
    ) -> int:
        stmt = select(func.count()).select_from(CrawledArticle)
        if ticker:
            stmt = stmt.where(CrawledArticle.tickers.any(ticker.upper()))
        if entity:
            stmt = stmt.where(CrawledArticle.metadata_["entity_keys"].contains([entity.strip().lower()]))
        if theme:
            stmt = stmt.where(CrawledArticle.metadata_["themes"].contains([theme.strip().lower()]))
        if source:
            stmt = stmt.where(CrawledArticle.source == source)
        if from_date:
            stmt = stmt.where(CrawledArticle.published_at >= from_date)
        if to_date:
            stmt = stmt.where(CrawledArticle.published_at <= to_date)
        if keyword:
            kw = f"%{keyword}%"
            stmt = stmt.where(
                CrawledArticle.title.ilike(kw) | CrawledArticle.content.ilike(kw)
            )
        result = await self._session.execute(stmt)
        return result.scalar() or 0


class CrawlJobRepository:
    """Async repository for CrawlJob."""

    def __init__(self, session: AsyncSession) -> None:
        self._session = session

    async def create(self, trigger: str = "scheduler") -> CrawlJob:
        job = CrawlJob(id=uuid.uuid4(), trigger=trigger)
        self._session.add(job)
        await self._session.flush()
        return job

    async def finish(
        self,
        job_id: uuid.UUID,
        status: str,
        pages_crawled: int,
        articles_found: int,
        articles_new: int,
        articles_failed: int = 0,
        error_message: Optional[str] = None,
    ) -> None:
        await self._session.execute(
            update(CrawlJob)
            .where(CrawlJob.id == job_id)
            .values(
                finished_at=datetime.utcnow(),
                status=status,
                pages_crawled=pages_crawled,
                articles_found=articles_found,
                articles_new=articles_new,
                articles_failed=articles_failed,
                error_message=error_message,
            )
        )

    async def list_jobs(self, limit: int = 20, offset: int = 0) -> Sequence[CrawlJob]:
        result = await self._session.execute(
            select(CrawlJob)
            .order_by(CrawlJob.started_at.desc())
            .limit(limit)
            .offset(offset)
        )
        return result.scalars().all()

    async def get_latest(self) -> Optional[CrawlJob]:
        result = await self._session.execute(
            select(CrawlJob).order_by(CrawlJob.started_at.desc()).limit(1)
        )
        return result.scalar_one_or_none()
