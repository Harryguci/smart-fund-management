"""Pydantic schemas for CrawlJob API responses."""

from __future__ import annotations

from datetime import datetime
from typing import Optional
from uuid import UUID

from pydantic import BaseModel, ConfigDict


class CrawlJobResponse(BaseModel):
    id: UUID
    started_at: datetime
    finished_at: Optional[datetime] = None
    status: str
    pages_crawled: int
    articles_found: int
    articles_new: int
    articles_failed: int
    trigger: str
    error_message: Optional[str] = None

    model_config = ConfigDict(from_attributes=True)


class TriggerCrawlRequest(BaseModel):
    """Request body for manually triggering a crawl."""
    sections: Optional[list[str]] = None  # override sections, None = use config


class CrawlStatusResponse(BaseModel):
    scheduler_running: bool
    next_run: Optional[datetime] = None
    last_job: Optional[CrawlJobResponse] = None
