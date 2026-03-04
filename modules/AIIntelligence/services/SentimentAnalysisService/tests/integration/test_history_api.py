"""Integration-ish tests for historical sentiment endpoints."""

from __future__ import annotations

from datetime import datetime, timedelta

from fastapi.testclient import TestClient

from app.main import app


client = TestClient(app)


def test_history_endpoint_returns_200_and_shape(monkeypatch):
    class _Agg:
        def __init__(self):
            self.period_start = datetime.utcnow() - timedelta(days=1)
            self.period_type = "daily"
            self.sentiment = "bullish"
            self.confidence = 0.8
            self.bullish_score = 0.8
            self.bearish_score = 0.1
            self.neutral_score = 0.1
            self.article_count = 10

    async def _fake_get_aggregates_for_ticker(self, **kwargs):
        return [_Agg()]

    monkeypatch.setattr(
        "app.db.repositories.sentiment_aggregate_repository.SentimentAggregateRepository.get_aggregates_for_ticker",
        _fake_get_aggregates_for_ticker,
    )

    resp = client.get("/api/v1/sentiment/history/TEST?period_type=daily&days=7")
    assert resp.status_code == 200
    data = resp.json()
    assert data["ticker"] == "TEST"
    assert data["period_type"] == "daily"
    assert len(data["points"]) == 1


def test_history_raw_endpoint_returns_200(monkeypatch):
    # If no DB is configured for tests, this endpoint may return empty history;
    # we only validate that the route exists and responds.
    resp = client.get("/api/v1/sentiment/history/raw/TEST?days=1")
    assert resp.status_code == 200

