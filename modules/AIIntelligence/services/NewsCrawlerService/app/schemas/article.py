"""Pydantic schemas for Article API responses."""

from __future__ import annotations

from datetime import datetime
from typing import Any, Dict, List, Optional
from uuid import UUID

from pydantic import BaseModel, ConfigDict, Field


class ArticleBase(BaseModel):
    url: str
    source: str = "cafef"
    title: str
    summary: Optional[str] = None
    author: Optional[str] = None
    published_at: Optional[datetime] = None
    thumbnail_url: Optional[str] = None
    tickers: List[str] = Field(default_factory=list)
    tags: List[str] = Field(default_factory=list)


class ArticleResponse(ArticleBase):
    """Full article response including content and metadata."""
    id: UUID
    content: Optional[str] = None
    crawled_at: datetime
    file_path: Optional[str] = None
    metadata_: Optional[Dict[str, Any]] = Field(None)

    model_config = ConfigDict(from_attributes=True, populate_by_name=True)


class ArticleListResponse(BaseModel):
    """Paginated article list response."""
    total: int
    limit: int
    offset: int
    items: List[ArticleResponse]


class ArticleChangesResponse(BaseModel):
    """Incremental ETL sync page — no total count for performance."""
    limit: int
    has_more: bool
    items: List[ArticleResponse]


class ArticleSummaryResponse(ArticleBase):
    """Lightweight article response (no content body) for list views."""
    id: UUID
    crawled_at: datetime

    model_config = ConfigDict(from_attributes=True)
