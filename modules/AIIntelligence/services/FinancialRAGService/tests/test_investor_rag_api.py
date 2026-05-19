from datetime import datetime, timedelta, timezone

import pytest
from fastapi.testclient import TestClient
from jose import jwt

from app.api.v1.endpoints import investor_rag
from app.core.config import settings
from app.main import app
from app.services.investor_fund_access_client import INVESTOR_PRIVATE_DOC_TYPE


def _make_token(payload: dict) -> str:
    return jwt.encode(payload, "test-secret", algorithm="HS256")


def _auth_headers(roles: list[str] | None = None, sub: str = "investor-1") -> dict:
    token = _make_token(
        {
            "sub": sub,
            "roles": roles or ["Investor"],
            "tenant_id": "tenant-a",
            "exp": int((datetime.now(timezone.utc) + timedelta(minutes=5)).timestamp()),
        }
    )
    return {"Authorization": f"Bearer {token}"}


class _FakeSessionContext:
    async def __aenter__(self):
        return object()

    async def __aexit__(self, exc_type, exc, tb):
        return None


class _FakeSessionFactory:
    def __call__(self):
        return _FakeSessionContext()


@pytest.fixture
def client(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", None)
    with TestClient(app) as test_client:
        yield test_client


def test_investor_documents_requires_investor_role(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    async def _allow_access(fund_id: str, authorization: str | None) -> None:
        return None

    monkeypatch.setattr(investor_rag, "assert_investor_has_fund_access", _allow_access)
    monkeypatch.setattr(investor_rag, "get_async_session_local", lambda: None)

    response = client.get(
        "/api/v1/investor/funds/fund-a/documents",
        headers=_auth_headers(roles=["FinanceSpecialist"]),
    )
    assert response.status_code == 403


def test_investor_documents_rejects_unsubscribed_fund(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    async def _deny_access(fund_id: str, authorization: str | None) -> None:
        from fastapi import HTTPException

        raise HTTPException(status_code=403, detail="You do not have access to this fund.")

    monkeypatch.setattr(investor_rag, "assert_investor_has_fund_access", _deny_access)

    response = client.get(
        "/api/v1/investor/funds/other-fund/documents",
        headers=_auth_headers(),
    )
    assert response.status_code == 403


def test_investor_query_uses_investor_audience(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(investor_rag, "get_async_session_local", lambda: _FakeSessionFactory())

    async def _allow_access(fund_id: str, authorization: str | None) -> None:
        return None

    captured: dict = {}

    async def _fake_execute(**kwargs):
        captured.update(kwargs)
        from app.schemas.rag import RagAnswerResponse

        return RagAnswerResponse(answer="ok", confidence=0.5, sources=[])

    monkeypatch.setattr(investor_rag, "assert_investor_has_fund_access", _allow_access)
    monkeypatch.setattr(investor_rag, "execute_fund_query", _fake_execute)

    response = client.post(
        "/api/v1/investor/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "What are my units?"},
    )

    assert response.status_code == 200
    assert captured.get("audience") == "investor"
    assert captured.get("fund_id") == "fund-a"


def test_investor_delete_forbidden_for_shared_doc(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    from types import SimpleNamespace

    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(investor_rag, "get_async_session_local", lambda: _FakeSessionFactory())

    async def _allow_access(fund_id: str, authorization: str | None) -> None:
        return None

    class _FakeRepo:
        async def get_by_id(self, doc_id: str, *, tenant_id: str | None = None):
            return SimpleNamespace(
                id=doc_id,
                fund_id="fund-a",
                doc_type="pdf",
                uploaded_by="admin-user",
                storage_path="/tmp/x.pdf",
            )

        async def delete_by_id(self, doc_id: str, *, tenant_id: str | None = None) -> bool:
            return True

    async def _fake_session():
        yield _FakeRepo()

    monkeypatch.setattr(investor_rag, "assert_investor_has_fund_access", _allow_access)
    monkeypatch.setattr(investor_rag, "DocumentRepository", lambda session: _FakeRepo())

    response = client.delete(
        "/api/v1/investor/funds/fund-a/documents/doc-1",
        headers=_auth_headers(),
    )
    assert response.status_code == 403


def test_investor_private_doc_type_constant():
    assert INVESTOR_PRIVATE_DOC_TYPE == "investor_private"
