# app/schemas/sentiment.py

from pydantic import BaseModel, Field
from typing import Literal
from datetime import datetime

class SentimentScore(BaseModel):
    """Sentiment score response."""
    sentiment: Literal["bullish", "bearish", "neutral"]
    confidence: float = Field(..., ge=0.0, le=1.0)
    bullish_score: float = Field(..., ge=0.0, le=1.0)
    bearish_score: float = Field(..., ge=0.0, le=1.0)
    neutral_score: float = Field(..., ge=0.0, le=1.0)

class SentimentResult(SentimentScore):
    """Extended sentiment result with metadata."""
    ticker: str
    article_count: int
    analyzed_at: datetime
    cache_hit: bool = False