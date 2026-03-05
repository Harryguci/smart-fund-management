from datetime import datetime

import pytest

from app.services.providers.provider_system_provider import ProviderSystemNewsProvider


@pytest.mark.asyncio
async def test_provider_system_parses_list_payload(monkeypatch):
    provider = ProviderSystemNewsProvider(
        base_url="http://example",
        api_key="test",
        rate_limit_rpm=1000,
        mode="ticker",
    )

    async def _fake_get_json_list(url: str, params: dict):
        return [
            {
                "title": "Apple reports Q4 earnings beat",
                "url": "https://example.com/apple",
                "summary": "Beat expectations",
                "source": "Reuters",
                "author": "Jane",
                "published_at": "2026-03-05T12:00:00Z",
                "ticker": "AAPL",
                "relevance_score": 0.9,
                "language": "en",
            }
        ]

    monkeypatch.setattr(provider, "_get_json_list", _fake_get_json_list)

    articles = await provider.get_news_by_ticker("AAPL", limit=10, from_date=datetime.utcnow())
    assert len(articles) == 1
    assert articles[0].ticker == "AAPL"
    assert articles[0].source in ("Reuters", "ProviderSystem")

    await provider.close()


@pytest.mark.asyncio
async def test_provider_system_returns_empty_on_error(monkeypatch):
    provider = ProviderSystemNewsProvider(
        base_url="http://example",
        api_key="test",
        rate_limit_rpm=1000,
        mode="ticker",
    )

    async def _boom(*args, **kwargs):
        raise RuntimeError("boom")

    monkeypatch.setattr(provider, "_fetch_ticker", _boom)
    articles = await provider.get_news_by_ticker("AAPL", limit=10)
    assert articles == []

    await provider.close()

