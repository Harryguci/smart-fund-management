"""Tests for ETL-backed guest news context."""

from __future__ import annotations

import pytest

from app.services import etl_news_context_client as client


def test_collect_search_terms_includes_symbol_and_news_keywords():
    groups = client._collect_search_terms("Tin tức mới nhất về cổ phiếu FPT", None)
    labels = [label for label, _ in groups]
    assert any("symbol FPT" in label for label in labels)


@pytest.mark.anyio
async def test_fetch_etl_news_returns_empty_without_etl_db(monkeypatch: pytest.MonkeyPatch):
    from app.core import config as config_module

    monkeypatch.setattr(config_module.settings, "ETL_DATABASE_URL", None)
    result = await client.fetch_etl_news_context_texts("Latest news about VNINDEX")
    assert result == ([], [])
