"""Pydantic schemas for sentiment analysis."""

from pydantic import BaseModel, Field
from typing import Literal
from datetime import datetime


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
    timestamp: datetime = Field(default_factory=datetime.utcnow)

    class Config:
        """Pydantic config."""

        json_schema_extra = {
            "example": {
                "status": "healthy",
                "service": "SentimentAnalysisService",
                "version": "1.0.0",
                "model_loaded": True,
                "timestamp": "2026-02-11T09:30:00Z",
            }
        }
