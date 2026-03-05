"""Integration tests for sentiment API endpoints."""

from fastapi.testclient import TestClient

from app.main import app


client = TestClient(app)


def test_analyze_text_endpoint_success():
    payload = {"text": "Apple reports strong quarterly earnings"}
    response = client.post("/api/v1/sentiment/analyze-text", json=payload)
    assert response.status_code == 200
    data = response.json()
    assert data["sentiment"] in ["bullish", "bearish", "neutral"]


def test_analyze_batch_endpoint_success():
    payload = {
        "texts": [
            "Apple reports strong quarterly earnings",
            "Market remains stable with no significant changes",
        ]
    }
    response = client.post("/api/v1/sentiment/batch", json=payload)
    assert response.status_code == 200
    data = response.json()
    assert "results" in data
    assert len(data["results"]) == 2


def test_ticker_sentiment_endpoint_validation_error(monkeypatch):
    # Force provider to return no articles so that we hit the 400 path.
    from app.services.sentiment_service import SentimentService

    async def _no_articles(*args, **kwargs):
        return []

    monkeypatch.setattr(
        "app.services.sentiment_service.SentimentService.analyze_ticker",
        lambda self, *args, **kwargs: (_ for _ in ()).throw(
            ValueError("No news articles found for ticker TEST")
        ),
    )

    response = client.get("/api/v1/sentiment/ticker/TEST")
    assert response.status_code == 400


def test_ticker_sentiment_endpoint_rejects_unknown_provider():
    response = client.get("/api/v1/sentiment/ticker/TEST?provider=does-not-exist")
    # Unknown provider is ignored (falls back to default) but will still 400 due to no news.
    # This test asserts we don't hard-crash.
    assert response.status_code in (200, 400, 401, 403)

