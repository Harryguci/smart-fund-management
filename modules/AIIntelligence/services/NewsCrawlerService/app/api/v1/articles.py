"""Articles API endpoints."""

from __future__ import annotations

import uuid
from datetime import datetime
from typing import Any, Dict, Optional

from fastapi import APIRouter, Depends, HTTPException, Query
from fastapi.encoders import jsonable_encoder
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.repositories import ArticleRepository
from app.db.session import get_db_session
from app.schemas.article import (
    ArticleChangesResponse,
    ArticleListResponse,
    ArticleResponse,
    ArticleSummaryResponse,
)

router = APIRouter(prefix="/articles", tags=["articles"])


def _get_repo(session: AsyncSession = Depends(get_db_session)) -> ArticleRepository:
    return ArticleRepository(session)


def _article_to_dict(article) -> Dict[str, Any]:
    """Convert CrawledArticle ORM instance to a plain dict for Pydantic validation.
    
    This is necessary because Pydantic's from_attributes collides with SQLAlchemy's
    Base.metadata class property when the column is named 'metadata'.
    """
    data = {
        "id": article.id,
        "url": article.url,
        "source": article.source,
        "title": article.title,
        "content": article.content,
        "summary": article.summary,
        "author": article.author,
        "published_at": article.published_at,
        "crawled_at": article.crawled_at,
        "thumbnail_url": article.thumbnail_url,
        "file_path": article.file_path,
        "tickers": article.tickers or [],
        "tags": article.tags or [],
        "metadata_": article.metadata_,  # matches Pydantic field name
    }
    return jsonable_encoder(data, exclude_none=True)


@router.get("", response_model=ArticleListResponse, summary="List articles with filters")
async def list_articles(
    ticker: Optional[str] = Query(None, description="Filter by stock ticker (e.g. HPG)"),
    entity: Optional[str] = Query(None, description="Filter by normalized entity key (e.g. gold, bitcoin, federal-reserve)"),
    theme: Optional[str] = Query(None, description="Filter by normalized theme (e.g. monetary-policy)"),
    source: Optional[str] = Query(None, description="Filter by source (e.g. cafef)"),
    from_date: Optional[datetime] = Query(None, description="Start datetime (ISO 8601)"),
    to_date: Optional[datetime] = Query(None, description="End datetime (ISO 8601)"),
    keyword: Optional[str] = Query(None, description="Full-text keyword filter"),
    limit: int = Query(50, ge=1, le=200, description="Page size"),
    offset: int = Query(0, ge=0, description="Page offset"),
    repo: ArticleRepository = Depends(_get_repo),
):
    """
    Return a paginated list of crawled news articles.

    Supports filtering by ticker symbol, source, date range, and keyword.
    """
    items = await repo.list_articles(
        ticker=ticker,
        entity=entity,
        theme=theme,
        source=source,
        from_date=from_date,
        to_date=to_date,
        keyword=keyword,
        limit=limit,
        offset=offset,
    )
    total = await repo.count_articles(
        ticker=ticker,
        entity=entity,
        theme=theme,
        source=source,
        from_date=from_date,
        to_date=to_date,
        keyword=keyword,
    )
    return ArticleListResponse(
        total=total,
        limit=limit,
        offset=offset,
        items=[ArticleResponse.model_validate(_article_to_dict(a)) for a in items],
    )


@router.get(
    "/changes",
    response_model=ArticleChangesResponse,
    summary="Incremental article sync for ETL (keyset pagination)",
)
async def list_article_changes(
    after_crawled_at: Optional[datetime] = Query(
        None,
        description="Return articles crawled strictly after this timestamp (ISO 8601)",
    ),
    after_id: Optional[uuid.UUID] = Query(
        None,
        description="Tie-breaker UUID when multiple rows share after_crawled_at",
    ),
    limit: int = Query(200, ge=1, le=200, description="Page size (max 200)"),
    repo: ArticleRepository = Depends(_get_repo),
):
    """
    Optimized endpoint for ETL incremental pulls.

    Uses keyset pagination on (crawled_at, id) without a total COUNT query.
    """
    items = await repo.list_articles_after_cursor(
        after_crawled_at=after_crawled_at,
        after_id=after_id,
        limit=limit,
    )
    return ArticleChangesResponse(
        limit=limit,
        has_more=len(items) == limit,
        items=[ArticleResponse.model_validate(_article_to_dict(a)) for a in items],
    )


@router.get(
    "/by-ticker/{ticker}",
    response_model=ArticleListResponse,
    summary="Get articles for a specific ticker",
)
async def articles_by_ticker(
    ticker: str,
    from_date: Optional[datetime] = Query(None),
    to_date: Optional[datetime] = Query(None),
    limit: int = Query(50, ge=1, le=200),
    offset: int = Query(0, ge=0),
    repo: ArticleRepository = Depends(_get_repo),
):
    """Convenience shortcut: articles mentioning the given stock ticker."""
    ticker = ticker.upper()
    items = await repo.list_articles(
        ticker=ticker, from_date=from_date, to_date=to_date, limit=limit, offset=offset
    )
    total = await repo.count_articles(ticker=ticker, from_date=from_date, to_date=to_date)
    return ArticleListResponse(
        total=total,
        limit=limit,
        offset=offset,
        items=[ArticleResponse.model_validate(_article_to_dict(a)) for a in items],
    )


@router.get(
    "/search",
    response_model=ArticleListResponse,
    summary="Full-text keyword search across articles",
)
async def search_articles(
    q: str = Query(..., min_length=2, description="Search keyword"),
    limit: int = Query(50, ge=1, le=200),
    offset: int = Query(0, ge=0),
    repo: ArticleRepository = Depends(_get_repo),
):
    """Search articles by keyword in title and content."""
    items = await repo.list_articles(keyword=q, limit=limit, offset=offset)
    total = await repo.count_articles()
    return ArticleListResponse(
        total=total, limit=limit, offset=offset,
        items=[ArticleResponse.model_validate(_article_to_dict(a)) for a in items],
    )


@router.get(
    "/{article_id}",
    response_model=ArticleResponse,
    summary="Get article by ID",
)
async def get_article(
    article_id: uuid.UUID,
    repo: ArticleRepository = Depends(_get_repo),
):
    """Return full article detail (including content body)."""
    article = await repo.get_by_id(article_id)
    if not article:
        raise HTTPException(status_code=404, detail="Article not found")
    return ArticleResponse.model_validate(_article_to_dict(article))
