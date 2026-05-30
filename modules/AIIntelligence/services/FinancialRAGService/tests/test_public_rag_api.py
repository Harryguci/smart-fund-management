"""Tests for anonymous guest RAG endpoints."""

from __future__ import annotations

import pytest
from fastapi.testclient import TestClient


def test_public_funds_returns_empty_without_db(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    from app.core import config as config_module

    monkeypatch.setattr(config_module.settings, "DATABASE_URL", None)

    response = client.get("/api/v1/public/funds")
    assert response.status_code == 200
    assert response.json() == {"funds": []}


def test_public_query_requires_fund_and_question(client: TestClient):
    response = client.post("/api/v1/public/query", json={"fundId": "", "question": ""})
    assert response.status_code == 422 or response.status_code == 400


def test_public_query_uses_guest_audience(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    from app.api.v1.endpoints import public_rag

    captured: dict = {}

    async def _fake_execute_fund_query(**kwargs):
        captured.update(kwargs)
        from app.schemas.rag import RagAnswerResponse

        return RagAnswerResponse(answer="Guest answer", confidence=0.9, sources=[])

    async def _fake_resolve(_fund_id: str):
        return "tenant-demo"

    class _FakeRepo:
        async def resolve_public_fund_tenant(self, fund_id: str):
            return await _fake_resolve(fund_id)

    class _FakeSession:
        async def __aenter__(self):
            return self

        async def __aexit__(self, *args):
            return None

    def _fake_session_factory():
        async def _factory():
            yield _FakeSession()

        return _FakeSession

    monkeypatch.setattr(public_rag, "get_async_session_local", lambda: _fake_session_factory())
    monkeypatch.setattr(public_rag.DocumentRepository, "__init__", lambda self, session: None)
    monkeypatch.setattr(
        public_rag.DocumentRepository,
        "resolve_public_fund_tenant",
        _FakeRepo().resolve_public_fund_tenant,
    )
    monkeypatch.setattr(public_rag, "execute_fund_query", _fake_execute_fund_query)

    response = client.post(
        "/api/v1/public/query",
        json={"fundId": "fund-a", "question": "What is the strategy?"},
    )
    assert response.status_code == 200
    assert response.json()["answer"] == "Guest answer"
    assert captured.get("audience") == "guest"
    assert captured.get("user_id") == "guest"
    body = captured.get("body")
    assert body is not None
    assert body.context is not None
    assert body.context.get("view") == "public"
    assert body.context.get("documentOnly") is not True
