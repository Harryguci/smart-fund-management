"""SQLAlchemy ORM models for NewsCrawlerService."""

from __future__ import annotations

import uuid
from datetime import datetime
from typing import List, Optional

from sqlalchemy import DateTime, Index, Integer, String, Text, UniqueConstraint
from sqlalchemy.dialects.postgresql import ARRAY, JSONB, UUID
from sqlalchemy.orm import Mapped, mapped_column

from app.db.session import Base


class CrawledArticle(Base):
    """Persisted news article crawled from a financial news source."""

    __tablename__ = "crawled_articles"

    id: Mapped[uuid.UUID] = mapped_column(
        UUID(as_uuid=True), primary_key=True, default=uuid.uuid4
    )
    # Canonical URL — used as the deduplication key
    url: Mapped[str] = mapped_column(String(2048), nullable=False, unique=True, index=True)
    source: Mapped[str] = mapped_column(String(64), nullable=False, default="cafef")

    title: Mapped[str] = mapped_column(String(1024), nullable=False)
    summary: Mapped[Optional[str]] = mapped_column(Text, nullable=True)
    content: Mapped[Optional[str]] = mapped_column(Text, nullable=True)
    author: Mapped[Optional[str]] = mapped_column(String(256), nullable=True)

    published_at: Mapped[Optional[datetime]] = mapped_column(DateTime(timezone=False), nullable=True)
    crawled_at: Mapped[datetime] = mapped_column(
        DateTime(timezone=False), nullable=False, default=datetime.utcnow
    )

    # JSONB arrays for flexible querying
    tickers: Mapped[Optional[List[str]]] = mapped_column(ARRAY(String), nullable=True)
    tags: Mapped[Optional[List[str]]] = mapped_column(ARRAY(String), nullable=True)

    thumbnail_url: Mapped[Optional[str]] = mapped_column(String(2048), nullable=True)
    # Path to physical JSON file (if file storage is enabled)
    file_path: Mapped[Optional[str]] = mapped_column(String(512), nullable=True)

    # Extra metadata as JSONB (section, page number found on, etc.)
    metadata_: Mapped[Optional[dict]] = mapped_column("metadata", JSONB, nullable=True)

    __table_args__ = (
        Index("ix_crawled_articles_published_at", "published_at"),
        Index("ix_crawled_articles_crawled_at", "crawled_at"),
        Index("ix_crawled_articles_crawled_at_id", "crawled_at", "id"),
        Index("ix_crawled_articles_source", "source"),
        # GIN index enables fast array containment queries: tickers @> ARRAY['HPG']
        Index("ix_crawled_articles_tickers", "tickers", postgresql_using="gin"),
    )

    def __repr__(self) -> str:
        return f"<CrawledArticle id={self.id} title={self.title[:40]!r}>"


class CrawlJob(Base):
    """Record of a single crawl execution cycle."""

    __tablename__ = "crawl_jobs"

    id: Mapped[uuid.UUID] = mapped_column(
        UUID(as_uuid=True), primary_key=True, default=uuid.uuid4
    )
    started_at: Mapped[datetime] = mapped_column(
        DateTime(timezone=False), nullable=False, default=datetime.utcnow
    )
    finished_at: Mapped[Optional[datetime]] = mapped_column(DateTime(timezone=False), nullable=True)
    status: Mapped[str] = mapped_column(
        String(32), nullable=False, default="running"
    )  # running | completed | failed

    pages_crawled: Mapped[int] = mapped_column(Integer, default=0)
    articles_found: Mapped[int] = mapped_column(Integer, default=0)
    articles_new: Mapped[int] = mapped_column(Integer, default=0)
    articles_failed: Mapped[int] = mapped_column(Integer, default=0)

    error_message: Mapped[Optional[str]] = mapped_column(Text, nullable=True)

    # Trigger: "scheduler" | "manual"
    trigger: Mapped[str] = mapped_column(String(32), nullable=False, default="scheduler")

    __table_args__ = (
        Index("ix_crawl_jobs_started_at", "started_at"),
    )

    def __repr__(self) -> str:
        return f"<CrawlJob id={self.id} status={self.status}>"
