"""Unit tests for AnalyticsService aggregation logic."""

from __future__ import annotations

from datetime import datetime, timedelta

import pytest

from app.services.analytics_service import AnalyticsService


class _FakeResult:
    def __init__(self, mapping):
        self._mapping = mapping

    def mappings(self):
        return self

    def one(self):
        return self._mapping


class _FakeSession:
    def __init__(self, mapping):
        self._mapping = mapping

    async def execute(self, stmt):
        return _FakeResult(self._mapping)


class _FakeAggregateRepo:
    def __init__(self):
        self.called_with = None

    async def upsert_aggregate(self, **kwargs):
        self.called_with = kwargs
        return kwargs


@pytest.mark.asyncio
async def test_aggregate_ticker_window_returns_none_when_no_data(monkeypatch):
    now = datetime.utcnow()
    session = _FakeSession(
        {
            "bullish_avg": None,
            "bearish_avg": None,
            "neutral_avg": None,
            "article_sum": None,
        }
    )
    service = AnalyticsService(session=session)  # type: ignore[arg-type]
    service._aggregate_repo = _FakeAggregateRepo()  # type: ignore[assignment]

    result = await service.aggregate_ticker_window(
        ticker="TEST",
        period_type="hourly",
        window_start=now - timedelta(hours=1),
        window_end=now,
    )
    assert result is None


@pytest.mark.asyncio
async def test_aggregate_ticker_window_selects_sentiment_and_confidence(monkeypatch):
    now = datetime.utcnow()
    session = _FakeSession(
        {
            "bullish_avg": 0.2,
            "bearish_avg": 0.7,
            "neutral_avg": 0.1,
            "article_sum": 42,
        }
    )
    service = AnalyticsService(session=session)  # type: ignore[arg-type]
    repo = _FakeAggregateRepo()
    service._aggregate_repo = repo  # type: ignore[assignment]

    result = await service.aggregate_ticker_window(
        ticker="TEST",
        period_type="hourly",
        window_start=now - timedelta(hours=1),
        window_end=now,
    )

    assert result is not None
    assert repo.called_with is not None
    assert repo.called_with["ticker"] == "TEST"
    assert repo.called_with["period_type"] == "hourly"
    assert repo.called_with["sentiment"] == "bearish"
    assert abs(repo.called_with["confidence"] - 0.7) < 1e-6
    assert repo.called_with["article_count"] == 42

