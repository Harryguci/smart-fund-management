"""Unit tests for sentiment service."""

import pytest
from app.services.sentiment_service import SentimentService
from app.ml.finbert_model import FinBERTModel
from app.schemas.sentiment import SentimentScore


@pytest.fixture
def sentiment_service():
    """Create sentiment service instance for testing."""
    model = FinBERTModel(model_name="ProsusAI/finbert", device="cpu")
    return SentimentService(finbert_model=model)


@pytest.mark.asyncio
async def test_analyze_text_success(sentiment_service):
    """Test successful text analysis."""
    text = "Apple reports strong quarterly earnings"
    result = await sentiment_service.analyze_text(text)

    assert isinstance(result, SentimentScore)
    assert result.sentiment in ["bullish", "bearish", "neutral"]
    assert 0.0 <= result.confidence <= 1.0
    assert 0.0 <= result.bullish_score <= 1.0
    assert 0.0 <= result.bearish_score <= 1.0
    assert 0.0 <= result.neutral_score <= 1.0


@pytest.mark.asyncio
async def test_analyze_text_empty(sentiment_service):
    """Test that empty text raises ValueError."""
    with pytest.raises(ValueError, match="Text cannot be empty"):
        await sentiment_service.analyze_text("")


@pytest.mark.asyncio
async def test_sentiment_score_validation(sentiment_service):
    """Test that sentiment scores sum to ~1.0."""
    text = "Market remains stable with no significant changes"
    result = await sentiment_service.analyze_text(text)

    total = result.bullish_score + result.bearish_score + result.neutral_score
    assert 0.99 <= total <= 1.01, f"Scores sum to {total}, expected ~1.0"


@pytest.mark.asyncio
async def test_confidence_matches_max_score(sentiment_service):
    """Test that confidence equals the maximum score."""
    text = "Stock market rallies on positive economic news"
    result = await sentiment_service.analyze_text(text)

    max_score = max(result.bullish_score, result.bearish_score, result.neutral_score)
    assert abs(result.confidence - max_score) < 0.01
