"""Pydantic schemas for news articles."""

from pydantic import BaseModel, Field, HttpUrl
from typing import Optional
from datetime import datetime


class NewsArticle(BaseModel):
    """News article schema."""

    title: str = Field(..., min_length=1, max_length=500)
    url: HttpUrl
    content: Optional[str] = None
    summary: Optional[str] = None
    source: str = Field(..., description="News source name")
    author: Optional[str] = None
    published_at: datetime
    ticker: Optional[str] = Field(None, description="Associated stock ticker")
    topic: Optional[str] = Field(None, description="Matched topic, theme, or market lens")
    relevance_score: Optional[float] = Field(None, ge=0.0, le=1.0)
    language: str = Field(default="en", description="Article language code")

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "title": "Apple Reports Strong Q4 Earnings",
                "url": "https://example.com/article",
                "content": "Apple Inc. reported...",
                "summary": "Apple beats earnings expectations",
                "source": "Reuters",
                "author": "John Doe",
                "published_at": "2026-02-11T10:00:00Z",
                "ticker": "AAPL",
                "relevance_score": 0.95,
                "language": "en",
            }
        }


class NewsArticleList(BaseModel):
    """List of news articles."""

    articles: list[NewsArticle]
    total: int
    provider: str = Field(..., description="Data provider name")

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "articles": [],
                "total": 10,
                "provider": "AlphaVantage",
            }
        }
