"""Tests for distributed ingestion internal document API."""

from pathlib import Path
from unittest.mock import AsyncMock, MagicMock, patch

import pytest
from fastapi.testclient import TestClient

from app.core.config import settings
from app.main import app


@pytest.fixture
def client(monkeypatch):
    monkeypatch.setattr(settings, "RAG_INTERNAL_SERVICE_KEY", "test-internal-key")
    return TestClient(app)


def test_internal_document_requires_key(client):
    response = client.get("/internal/v1/documents/doc-1/file")
    assert response.status_code == 401


def test_internal_document_rejects_wrong_key(client):
    response = client.get(
        "/internal/v1/documents/doc-1/file",
        headers={"X-RAG-Internal-Key": "wrong"},
    )
    assert response.status_code == 401


def test_internal_document_returns_pdf(client, tmp_path, monkeypatch):
    doc_id = "11111111-1111-1111-1111-111111111111"
    storage_rel = "tenant-a/fund-a/doc.pdf"
    pdf_path = tmp_path / storage_rel
    pdf_path.parent.mkdir(parents=True)
    pdf_path.write_bytes(b"%PDF-1.4 test")

    monkeypatch.setattr(settings, "STORAGE_BASE_PATH", str(tmp_path))

    mock_doc = MagicMock()
    mock_doc.id = doc_id
    mock_doc.storage_path = storage_rel
    mock_doc.title = "doc.pdf"

    mock_repo = MagicMock()
    mock_repo.get_by_id = AsyncMock(return_value=mock_doc)

    mock_session = MagicMock()
    mock_session.__aenter__ = AsyncMock(return_value=mock_session)
    mock_session.__aexit__ = AsyncMock(return_value=None)

    mock_factory = MagicMock(return_value=mock_session)

    with patch(
        "app.api.v1.endpoints.internal.get_async_session_local",
        return_value=mock_factory,
    ), patch(
        "app.api.v1.endpoints.internal.DocumentRepository",
        return_value=mock_repo,
    ):
        response = client.get(
            f"/internal/v1/documents/{doc_id}/file",
            headers={"X-RAG-Internal-Key": "test-internal-key"},
        )

    assert response.status_code == 200
    assert response.content.startswith(b"%PDF")


@pytest.mark.asyncio
async def test_fetch_document_to_temp(monkeypatch, tmp_path):
    from app.services.document_fetch import fetch_document_to_temp

    monkeypatch.setattr(settings, "RAG_INTERNAL_API_BASE_URL", "http://rag-api:8001")
    monkeypatch.setattr(settings, "RAG_INTERNAL_SERVICE_KEY", "secret")

    class FakeResponse:
        content = b"%PDF-remote"

        def raise_for_status(self):
            return None

    class FakeClient:
        def __init__(self, *args, **kwargs):
            pass

        async def __aenter__(self):
            return self

        async def __aexit__(self, *args):
            return None

        async def get(self, url, headers=None):
            assert url.endswith("/internal/v1/documents/doc-xyz/file")
            assert headers["X-RAG-Internal-Key"] == "secret"
            return FakeResponse()

    with patch("app.services.document_fetch.httpx.AsyncClient", FakeClient):
        path = await fetch_document_to_temp("doc-xyz")

    assert path is not None
    assert path.read_bytes() == b"%PDF-remote"
    path.unlink(missing_ok=True)
