"""Unit tests for sentiment service."""

from datetime import datetime, timedelta

import pytest

from app.ml.finbert_model import FinBERTModel
from app.schemas.news import NewsArticle
from app.schemas.sentiment import SentimentScore, TickerSentimentHistoryResponse, TickerSentimentResult
from app.services.providers.news_provider import NewsProvider
from app.services.sentiment_service import SentimentService


@pytest.fixture
def sentiment_service():
    """Create sentiment service instance for testing."""
    model = FinBERTModel(model_name="ProsusAI/finbert", device="cpu")
    # Use a no-op provider stub; ticker-specific tests will override as needed.
    class _NoopProvider(NewsProvider):
        async def get_news_by_ticker(self, *args, **kwargs):
            return []

        async def get_general_news(self, *args, **kwargs):
            return []

        def get_provider_name(self) -> str:  # pragma: no cover - simple stub
            return "Noop"

        async def health_check(self) -> bool:  # pragma: no cover - simple stub
            return True

    return SentimentService(finbert_model=model, news_provider=_NoopProvider())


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


@pytest.mark.asyncio
async def test_analyze_batch_text_success(sentiment_service):
    """Test batch text analysis returns scores for each input."""
    texts = [
        "Apple reports strong quarterly earnings",
        "Market remains stable with no significant changes",
    ]
    results = await sentiment_service.analyze_batch_text(texts)

    assert len(results) == len(texts)
    for score in results:
        assert isinstance(score, SentimentScore)


@pytest.mark.asyncio
async def test_analyze_batch_text_raises_on_empty_text(sentiment_service):
    """Test that empty text in batch raises ValueError."""
    texts = ["Valid text", ""]
    with pytest.raises(ValueError, match="Texts in batch cannot be empty"):
        await sentiment_service.analyze_batch_text(texts)


class _StubNewsProvider(NewsProvider):
    """Stub provider returning deterministic articles for ticker tests."""

    def __init__(self, articles):
        self._articles = articles

    async def get_news_by_ticker(self, *args, **kwargs):
        return self._articles

    async def get_general_news(self, *args, **kwargs):  # pragma: no cover - not used here
        return []

    def get_provider_name(self) -> str:
        return "StubProvider"

    async def health_check(self) -> bool:  # pragma: no cover - trivial
        return True


@pytest.mark.asyncio
async def test_analyze_ticker_success():
    """Test aggregated ticker sentiment using stub news provider."""
    model = FinBERTModel(model_name="ProsusAI/finbert", device="cpu")
    articles = [
        NewsArticle(
            title="Company reports record profits",
            url="https://example.com/a",
            content="",
            summary="Strong results",
            source="Test",
            author=None,
            published_at=datetime.utcnow(),
            ticker="TEST",
            relevance_score=0.9,
            language="en",
        ),
        NewsArticle(
            title="Company faces minor headwinds",
            url="https://example.com/b",
            content="",
            summary="Some concerns",
            source="Test",
            author=None,
            published_at=datetime.utcnow(),
            ticker="TEST",
            relevance_score=0.5,
            language="en",
        ),
    ]
    provider = _StubNewsProvider(articles)
    service = SentimentService(finbert_model=model, news_provider=provider)

    result = await service.analyze_ticker("TEST", lookback_hours=24, limit=10)
    assert isinstance(result, TickerSentimentResult)
    assert result.ticker == "TEST"
    assert result.article_count >= 1
    assert result.provider_used == "StubProvider"


@pytest.mark.asyncio
async def test_analyze_ticker_raises_on_no_articles():
    """Test that analyze_ticker raises if no articles are available."""
    model = FinBERTModel(model_name="ProsusAI/finbert", device="cpu")
    provider = _StubNewsProvider([])
    service = SentimentService(finbert_model=model, news_provider=provider)

    with pytest.raises(ValueError, match="No news articles found for ticker"):
        await service.analyze_ticker("TEST")


@pytest.mark.asyncio
async def test_get_ticker_history_builds_response():
    """Test that get_ticker_history wraps points into a response."""
    model = FinBERTModel(model_name="ProsusAI/finbert", device="cpu")
    service = SentimentService(finbert_model=model, news_provider=_StubNewsProvider([]))

    now = datetime.utcnow()
    points = []
    response = await service.get_ticker_history(ticker="TEST", points=points)
    assert isinstance(response, TickerSentimentHistoryResponse)
    assert response.ticker == "TEST"
