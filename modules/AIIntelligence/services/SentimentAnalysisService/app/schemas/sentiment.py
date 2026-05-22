"""Pydantic schemas for sentiment analysis."""

from datetime import datetime, timezone
from typing import Literal, Optional

from pydantic import BaseModel, Field


class SentimentScore(BaseModel):
    """Sentiment score response."""

    sentiment: Literal["bullish", "bearish", "neutral"]
    confidence: float = Field(..., ge=0.0, le=1.0, description="Confidence of the prediction")
    bullish_score: float = Field(..., ge=0.0, le=1.0, description="Bullish probability")
    bearish_score: float = Field(..., ge=0.0, le=1.0, description="Bearish probability")
    neutral_score: float = Field(..., ge=0.0, le=1.0, description="Neutral probability")

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "sentiment": "bullish",
                "confidence": 0.85,
                "bullish_score": 0.85,
                "bearish_score": 0.10,
                "neutral_score": 0.05,
            }
        }


class AnalyzeTextRequest(BaseModel):
    """Request to analyze text sentiment."""

    text: str = Field(
        ...,
        min_length=1,
        max_length=5000,
        description="Financial news text to analyze",
    )

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "text": "Apple reports strong quarterly earnings, stock soars 10%"
            }
        }


class HealthResponse(BaseModel):
    """Health check response."""

    status: str
    service: str
    version: str
    model_loaded: bool = False
    database_connected: bool = False
    timestamp: datetime = Field(default_factory=lambda: datetime.now(timezone.utc))

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "status": "healthy",
                "service": "SentimentAnalysisService",
                "version": "1.0.0",
                "model_loaded": True,
                "database_connected": True,
                "timestamp": "2026-02-11T09:30:00Z",
            }
        }


class BatchAnalyzeTextRequest(BaseModel):
    """Request payload for batch text sentiment analysis."""

    texts: list[str] = Field(
        ...,
        min_length=1,
        description="List of financial texts to analyze in order",
    )

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "texts": [
                    "Apple reports record quarterly earnings, stock soars 15%",
                    "Global markets remain cautious amid inflation concerns",
                ]
            }
        }


class BatchAnalyzeTextResult(BaseModel):
    """Result payload for batch text sentiment analysis."""

    results: list[SentimentScore] = Field(
        ..., description="List of sentiment scores in the same order as input texts"
    )


class TickerSentimentRequest(BaseModel):
    """Query parameters for ticker sentiment analysis."""

    provider: Optional[str] = Field(
        default=None,
        description="Optional provider override (alpha_vantage, newsapi, custom_crawler)",
    )
    lookback_hours: int = Field(
        default=24,
        ge=1,
        le=168,
        description="How many past hours of news to consider when aggregating sentiment",
    )
    limit: int = Field(
        default=50,
        ge=1,
        le=200,
        description="Maximum number of news articles to analyze for the ticker",
    )


class TickerSentimentResult(SentimentScore):
    """Aggregated sentiment result for a ticker over a time window."""

    ticker: str = Field(..., description="Stock ticker symbol, e.g., AAPL")
    topic: Optional[str] = Field(default=None, description="Optional matched market topic or asset theme")
    article_count: int = Field(
        ...,
        ge=0,
        description="Number of articles analyzed for this ticker in the given window",
    )
    from_timestamp: datetime = Field(
        ..., description="Start of the time window used for aggregation (UTC)"
    )
    to_timestamp: datetime = Field(
        ..., description="End of the time window used for aggregation (UTC)"
    )
    provider_used: str = Field(
        ..., description="Name of the underlying news provider used for this analysis"
    )
    cache_hit: bool = Field(
        default=False,
        description="Indicates whether the response was served from cache",
    )


class TickerHistoryPoint(BaseModel):
    """Single point in ticker sentiment history."""

    timestamp: datetime = Field(..., description="Timestamp of the aggregated sentiment")
    sentiment: Literal["bullish", "bearish", "neutral"]
    bullish_score: float = Field(..., ge=0.0, le=1.0)
    bearish_score: float = Field(..., ge=0.0, le=1.0)
    neutral_score: float = Field(..., ge=0.0, le=1.0)
    article_count: int = Field(
        ...,
        ge=0,
        description="Number of articles contributing to this point",
    )


class TickerSentimentHistoryResponse(BaseModel):
    """History response for ticker sentiment."""

    ticker: str = Field(..., description="Stock ticker symbol, e.g., AAPL")
    points: list[TickerHistoryPoint] = Field(
        default_factory=list, description="Time-ordered sentiment history points"
    )


class TickerAggregatePoint(BaseModel):
    """Aggregated sentiment point for a given period window."""

    timestamp: datetime = Field(..., description="Start timestamp of the aggregation window (UTC)")
    period_type: Literal["hourly", "daily", "weekly"] = Field(..., description="Aggregation period")
    sentiment: Literal["bullish", "bearish", "neutral"]
    confidence: float = Field(..., ge=0.0, le=1.0)
    bullish_score: float = Field(..., ge=0.0, le=1.0)
    bearish_score: float = Field(..., ge=0.0, le=1.0)
    neutral_score: float = Field(..., ge=0.0, le=1.0)
    article_count: int = Field(..., ge=0)


class TickerAggregateHistoryResponse(BaseModel):
    """Aggregated history response for ticker sentiment."""

    ticker: str = Field(..., description="Stock ticker symbol, e.g., AAPL")
    period_type: Literal["hourly", "daily", "weekly"] = Field(..., description="Aggregation period")
    points: list[TickerAggregatePoint] = Field(default_factory=list)


class SentimentExplainResponse(BaseModel):
    """DeepSeek narrative explanation of a ticker sentiment snapshot."""

    ticker: str
    explanation: str = Field(..., description="Markdown explanation for admins")
    model: str = Field(..., description="LLM model id used")
    provider: str = Field(..., description="LLM provider, e.g. deepseek")
    language: str = Field(default="vi", description="Response language code")

