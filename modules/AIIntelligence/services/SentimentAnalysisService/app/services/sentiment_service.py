"""Core sentiment analysis service."""

from typing import Dict
from app.ml.finbert_model import FinBERTModel
from app.schemas.sentiment import SentimentScore
import logging

logger = logging.getLogger(__name__)


class SentimentService:
    """Core service for sentiment analysis operations."""

    def __init__(self, finbert_model: FinBERTModel):
        """
        Initialize sentiment service.

        Args:
            finbert_model: FinBERT model instance
        """
        self.model = finbert_model

    async def analyze_text(self, text: str) -> SentimentScore:
        """
        Analyze sentiment of arbitrary text.

        Args:
            text: Text to analyze

        Returns:
            SentimentScore with classification

        Raises:
            ValueError: If text is empty
        """
        if not text or len(text.strip()) == 0:
            raise ValueError("Text cannot be empty")

        logger.info(f"Analyzing text sentiment (length: {len(text)} chars)")

        # Get predictions from FinBERT
        scores = self.model.predict(text)

        # Determine primary sentiment
        sentiment = max(scores, key=scores.get)
        confidence = scores[sentiment]

        logger.info(
            f"Sentiment analysis complete: {sentiment} (confidence: {confidence:.2f})"
        )

        return SentimentScore(
            sentiment=sentiment,
            confidence=confidence,
            bullish_score=scores["bullish"],
            bearish_score=scores["bearish"],
            neutral_score=scores["neutral"],
        )
