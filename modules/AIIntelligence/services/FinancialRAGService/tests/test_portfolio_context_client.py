from __future__ import annotations

import pytest

from app.core.config import settings
from app.services import portfolio_context_client


class _FakeResponse:
    def __init__(self, status_code: int, payload):
        self.status_code = status_code
        self._payload = payload

    def json(self):
        return self._payload


class _FakeAsyncClient:
    def __init__(self, responses: dict[str, _FakeResponse], **kwargs):
        self._responses = responses

    async def __aenter__(self):
        return self

    async def __aexit__(self, exc_type, exc, tb):
        return None

    async def get(self, url: str, headers: dict[str, str]):
        return self._responses.get(url, _FakeResponse(404, {"error": "not found"}))


@pytest.mark.anyio
async def test_fetch_portfolio_context_text_computes_live_unrealized_pnl(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "TRADING_API_BASE_URL", "http://trading")
    monkeypatch.setattr(settings, "TRADING_API_TIMEOUT_SECONDS", 5.0)
    monkeypatch.setattr(settings, "MARKET_DATA_API_BASE_URL", "http://market")

    responses = {
        "http://trading/api/admin/trading/portfolios?fundId=fund-a": _FakeResponse(
            200,
            [{"portfolioId": "portfolio-1", "name": "Growth Portfolio", "baseCurrency": "USD"}],
        ),
        "http://trading/api/admin/trading/portfolios/portfolio-1/positions": _FakeResponse(
            200,
            [
                {"symbol": "AAA", "quantity": 10, "avgCost": 100},
                {"symbol": "BBB", "quantity": 5, "avgCost": 200},
            ],
        ),
        "http://market/api/market-data/v1/quotes/AAA": _FakeResponse(
            200,
            {"symbol": "AAA", "lastPrice": 110, "currency": "USD"},
        ),
        "http://market/api/market-data/v1/quotes/BBB": _FakeResponse(
            200,
            {"symbol": "BBB", "lastPrice": 180, "currency": "USD"},
        ),
    }

    monkeypatch.setattr(portfolio_context_client.httpx, "AsyncClient", lambda **kwargs: _FakeAsyncClient(responses, **kwargs))

    text = await portfolio_context_client.fetch_portfolio_context_text(
        "What is the current profit/loss of this fund?",
        "fund-a",
        "Bearer test-token",
    )

    assert text is not None
    assert "Portfolio ID: portfolio-1" in text
    assert "Current market value (priced positions): 2,000.00" in text
    assert "Current unrealized profit/loss (priced positions): 0.00" in text
    assert "Current unrealized return (priced positions): 0.00%" in text


@pytest.mark.anyio
async def test_fetch_portfolio_context_text_reports_partial_quote_coverage(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "TRADING_API_BASE_URL", "http://trading")
    monkeypatch.setattr(settings, "TRADING_API_TIMEOUT_SECONDS", 5.0)
    monkeypatch.setattr(settings, "MARKET_DATA_API_BASE_URL", "http://market")

    responses = {
        "http://trading/api/admin/trading/portfolios/portfolio-2/positions": _FakeResponse(
            200,
            [
                {"symbol": "AAA", "quantity": 10, "avgCost": 100},
                {"symbol": "BBB", "quantity": 2, "avgCost": 50},
            ],
        ),
        "http://market/api/market-data/v1/quotes/AAA": _FakeResponse(
            200,
            {"symbol": "AAA", "lastPrice": 120, "currency": "USD"},
        ),
        "http://market/api/market-data/v1/quotes/BBB": _FakeResponse(404, {"error": "missing"}),
    }

    monkeypatch.setattr(portfolio_context_client.httpx, "AsyncClient", lambda **kwargs: _FakeAsyncClient(responses, **kwargs))

    text = await portfolio_context_client.fetch_portfolio_context_text(
        "Show fund performance",
        "fund-b",
        "Bearer test-token",
        query_context={"portfolioId": "portfolio-2", "portfolioName": "Balanced"},
    )

    assert text is not None
    assert "Quote coverage: 1/2 positions (50.00%)" in text
    assert "Missing live quotes for: BBB" in text
    assert "Portfolio name: Balanced" in text

