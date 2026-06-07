from datetime import datetime, timedelta, timezone
from pathlib import Path

import pytest
from fastapi.testclient import TestClient
from jose import jwt

from app.api.v1.endpoints import rag
from app.core.config import Settings, settings
from app.main import app
from app.schemas.rag import RagAnswerResponse, RagSourceItem


def _make_token(payload: dict) -> str:
    # Signature is validated by gateway in production; service reads claims.
    return jwt.encode(payload, "test-secret", algorithm="HS256")


def _auth_headers(roles: list[str] | None = None, tenant_id: str = "tenant-a") -> dict:
    token = _make_token(
        {
            "sub": "user-1",
            "roles": roles or ["FinanceSpecialist"],
            "tenant_id": tenant_id,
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
    # Prevent lifespan startup from running DB migrations during API tests.
    monkeypatch.setattr(settings, "DATABASE_URL", None)
    with TestClient(app) as test_client:
        yield test_client


def test_get_documents_requires_auth(client: TestClient):
    response = client.get("/api/v1/funds/fund-a/documents")

    assert response.status_code == 401
    assert response.json()["detail"] == "Not authenticated"


def test_get_documents_returns_empty_when_db_not_configured(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", None)
    monkeypatch.setattr(rag, "get_async_session_local", lambda: None)

    response = client.get("/api/v1/funds/fund-a/documents", headers=_auth_headers())

    assert response.status_code == 200
    assert response.json() == {"documents": []}


def test_query_returns_config_message_when_db_not_configured(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", None)
    monkeypatch.setattr(rag, "get_async_session_local", lambda: None)

    response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "What is NAV?"},
    )

    assert response.status_code == 200
    body = response.json()
    assert body["confidence"] == 0.0
    assert body["sources"] == []
    assert "Document storage is not configured" in body["answer"]


def test_query_returns_config_message_when_ai_not_configured(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "EMBEDDING_PROVIDER", "voyage")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "")
    monkeypatch.setattr(settings, "LLM_PROVIDER", "self_hosted")
    monkeypatch.setattr(settings, "SELF_HOSTED_LLM_BASE_URL", "")
    monkeypatch.setattr(settings, "RAG_LLM_MODEL", "")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "What is NAV?"},
    )

    assert response.status_code == 200
    body = response.json()
    assert body["confidence"] == 0.0
    assert body["sources"] == []
    assert "AI services are not configured" in body["answer"]


def test_query_returns_answer_and_sources_when_query_succeeds(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "LLM_PROVIDER", "self_hosted")
    monkeypatch.setattr(settings, "EMBEDDING_PROVIDER", "voyage")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(settings, "SELF_HOSTED_LLM_BASE_URL", "http://localhost:8003/v1")
    monkeypatch.setattr(settings, "RAG_LLM_MODEL", "mistralai/Mistral-7B-Instruct-v0.3")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    async def _fake_execute_fund_query(**kwargs):
        assert kwargs["fund_id"] == "fund-a"
        assert kwargs["tenant_id"] == "tenant-a"
        assert kwargs["body"].question == "Summarize risk profile"
        return RagAnswerResponse(
            answer="Risk is moderate due to sector concentration.",
            confidence=0.87,
            conversationId="conv-1",
            latencyMs=12.5,
            disclaimer="AI-generated answer. Verify with cited sources before acting.",
            sources=[
                RagSourceItem(
                    documentId="doc-1",
                    title="Q1 Report",
                    page=3,
                    snippet="Sector allocation is concentrated...",
                    score=0.91,
                    chunkId="chunk-1",
                )
            ],
        )

    monkeypatch.setattr(rag, "execute_fund_query", _fake_execute_fund_query)

    response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "Summarize risk profile", "conversationId": "conv-1"},
    )

    assert response.status_code == 200
    body = response.json()
    assert body["answer"] == "Risk is moderate due to sector concentration."
    assert body["confidence"] == 0.87
    assert body["conversationId"] == "conv-1"
    assert body["latencyMs"] is not None
    assert body["disclaimer"] is not None
    assert len(body["sources"]) == 1
    assert body["sources"][0]["documentId"] == "doc-1"
    assert body["sources"][0]["title"] == "Q1 Report"
    assert body["sources"][0]["page"] == 3


def test_query_includes_live_portfolio_context_when_available(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "LLM_PROVIDER", "self_hosted")
    monkeypatch.setattr(settings, "EMBEDDING_PROVIDER", "voyage")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(settings, "SELF_HOSTED_LLM_BASE_URL", "http://localhost:8003/v1")
    monkeypatch.setattr(settings, "RAG_LLM_MODEL", "mistralai/Mistral-7B-Instruct-v0.3")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    import app.services.query_orchestrator as orchestrator

    async def _fake_fetch_portfolio_context_text(*args, **kwargs):
        return "[Live portfolio context]\nCurrent unrealized profit/loss (priced positions): 123.45"

    async def _noop_async(*args, **kwargs):
        return None

    async def _fake_query_fund(*, client_context_text: str | None = None, **kwargs):
        assert client_context_text is not None
        assert "Live portfolio profit/loss context from Trading Service" in client_context_text
        assert "Current unrealized profit/loss" in client_context_text
        return ("Portfolio is profitable.", 0.91, [])

    async def _fake_publish_rag_query_completed(**kwargs):
        return None

    monkeypatch.setattr(orchestrator, "fetch_portfolio_context_text", _fake_fetch_portfolio_context_text)
    async def _noop_list(*args, **kwargs):
        return []

    async def _noop_bundle(*args, **kwargs):
        return ([], [])

    monkeypatch.setattr(orchestrator, "fetch_fund_facts_summary_text", _noop_async)
    monkeypatch.setattr(orchestrator, "fetch_market_context_texts", _noop_list)
    monkeypatch.setattr(orchestrator, "fetch_news_context_texts", _noop_bundle)
    monkeypatch.setattr(orchestrator, "query_fund", _fake_query_fund)
    monkeypatch.setattr(orchestrator, "publish_rag_query_completed", _fake_publish_rag_query_completed)
    monkeypatch.setattr(orchestrator, "QueryLogRepository", lambda session: type("L", (), {"create": _noop_async})())

    response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "What is the current profit/loss?", "context": {"portfolioId": "portfolio-1"}},
    )

    assert response.status_code == 200
    assert response.json()["answer"] == "Portfolio is profitable."


def test_query_returns_news_sources_with_urls(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "LLM_PROVIDER", "self_hosted")
    monkeypatch.setattr(settings, "EMBEDDING_PROVIDER", "voyage")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(settings, "SELF_HOSTED_LLM_BASE_URL", "http://localhost:8003/v1")
    monkeypatch.setattr(settings, "RAG_LLM_MODEL", "mistralai/Mistral-7B-Instruct-v0.3")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    import app.services.query_orchestrator as orchestrator

    async def _noop_async(*args, **kwargs):
        return None

    async def _noop_list(*args, **kwargs):
        return []

    async def _fake_news_bundle(*args, **kwargs):
        return (
            ["### Latest system news for VIC\n[News article 1]\nTitle: Vingroup expands EV strategy"],
            [
                {
                    "documentId": "news-1",
                    "title": "Vingroup expands EV strategy",
                    "page": 1,
                    "snippet": "Vingroup expands EV strategy",
                    "score": 1.0,
                    "chunkId": None,
                    "sourceType": "news",
                    "url": "https://news.example.com/vingroup-ev",
                    "displayUrl": "news.example.com",
                    "publishedAt": "2026-06-06T00:00:00Z",
                }
            ],
        )

    async def _fake_query_fund(**kwargs):
        return ("News answer", 0.82, [])

    async def _fake_publish_rag_query_completed(**kwargs):
        return None

    monkeypatch.setattr(orchestrator, "fetch_fund_facts_summary_text", _noop_async)
    monkeypatch.setattr(orchestrator, "fetch_portfolio_context_text", _noop_async)
    monkeypatch.setattr(orchestrator, "fetch_market_context_texts", _noop_list)
    monkeypatch.setattr(orchestrator, "fetch_news_context_texts", _fake_news_bundle)
    monkeypatch.setattr(orchestrator, "query_fund", _fake_query_fund)
    monkeypatch.setattr(orchestrator, "publish_rag_query_completed", _fake_publish_rag_query_completed)
    monkeypatch.setattr(orchestrator, "QueryLogRepository", lambda session: type("L", (), {"create": _noop_async})())

    response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "What happened to VIC in the latest news?"},
    )

    assert response.status_code == 200
    body = response.json()
    assert len(body["sources"]) == 1
    assert body["sources"][0]["sourceType"] == "news"
    assert body["sources"][0]["url"] == "https://news.example.com/vingroup-ev"
    assert body["sources"][0]["displayUrl"] == "news.example.com"


def test_query_returns_config_message_when_deepseek_missing_api_key(
    client: TestClient, monkeypatch: pytest.MonkeyPatch
):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "LLM_PROVIDER", "deepseek")
    monkeypatch.setattr(settings, "EMBEDDING_PROVIDER", "voyage")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(settings, "DEEPSEEK_API_KEY", "")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "What is NAV?"},
    )

    assert response.status_code == 200
    body = response.json()
    assert body["confidence"] == 0.0
    assert "llm.deepseek.api_key:not_configured" in body["answer"]


def test_upload_rejects_non_pdf_file(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    response = client.post(
        "/api/v1/funds/fund-a/documents",
        headers=_auth_headers(),
        files={"file": ("notes.txt", b"not a pdf", "text/plain")},
    )

    assert response.status_code == 400
    assert response.json()["detail"] == "Only PDF files are accepted."


def test_full_user_flow_upload_process_query_with_logging(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "LLM_PROVIDER", "self_hosted")
    monkeypatch.setattr(settings, "EMBEDDING_PROVIDER", "voyage")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(settings, "SELF_HOSTED_LLM_BASE_URL", "http://localhost:8003/v1")
    monkeypatch.setattr(settings, "RAG_LLM_MODEL", "mistralai/Mistral-7B-Instruct-v0.3")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    state: dict[str, object] = {
        "enqueued": [],
        "created_docs": [],
        "query_logs": [],
    }

    class _FakeDocument:
        id = "doc-123"
        title = "factsheet.pdf"
        doc_type = "pdf"
        status = "processing"
        error_message = None
        uploaded_at = datetime.now(timezone.utc)

    class _FakeDocumentRepository:
        def __init__(self, session):
            self._session = session

        async def create(self, **kwargs):
            state["created_docs"].append(kwargs)
            return _FakeDocument()

    class _FakeIngestionQueue:
        async def enqueue(self, job):
            state["enqueued"].append(job)

    class _FakeQueryLogRepository:
        def __init__(self, session):
            self._session = session

        async def create(self, **kwargs):
            state["query_logs"].append(kwargs)
            return kwargs

    import app.services.query_orchestrator as orchestrator

    async def _fake_query_fund(*, fund_id: str, tenant_id: str, question: str, session, **kwargs):
        assert fund_id == "fund-a"
        assert tenant_id == "tenant-a"
        return (
            "This fund has stable long-term growth.",
            0.96,
            [("doc-123", "factsheet.pdf", 2, "Long-term CAGR remains stable.", 0.94, "chunk-7")],
        )

    async def _fake_publish_rag_query_completed(**kwargs):
        return None

    async def _noop_none(*args, **kwargs):
        return None

    async def _noop_list(*args, **kwargs):
        return []

    async def _noop_bundle(*args, **kwargs):
        return ([], [])

    monkeypatch.setattr(rag, "DocumentRepository", _FakeDocumentRepository)
    monkeypatch.setattr(rag, "ingestion_queue", _FakeIngestionQueue())
    monkeypatch.setattr(rag, "save_document", lambda *args, **kwargs: ("doc-123", "tenant-a/fund-a/doc-123.pdf"))
    monkeypatch.setattr(orchestrator, "fetch_fund_facts_summary_text", _noop_none)
    monkeypatch.setattr(orchestrator, "fetch_portfolio_context_text", _noop_none)
    monkeypatch.setattr(orchestrator, "fetch_market_context_texts", _noop_list)
    monkeypatch.setattr(orchestrator, "fetch_news_context_texts", _noop_bundle)
    monkeypatch.setattr(orchestrator, "query_fund", _fake_query_fund)
    monkeypatch.setattr(orchestrator, "QueryLogRepository", _FakeQueryLogRepository)
    monkeypatch.setattr(orchestrator, "publish_rag_query_completed", _fake_publish_rag_query_completed)

    upload_response = client.post(
        "/api/v1/funds/fund-a/documents",
        headers=_auth_headers(),
        files={"file": ("factsheet.pdf", b"%PDF-1.7 mock content", "application/pdf")},
    )

    assert upload_response.status_code == 201
    upload_body = upload_response.json()
    assert upload_body["documentId"] == "doc-123"
    assert upload_body["status"] == "processing"
    assert len(state["enqueued"]) == 1

    query_response = client.post(
        "/api/v1/funds/fund-a/query",
        headers=_auth_headers(),
        json={"question": "How is growth trend?", "conversationId": "conv-full-flow"},
    )

    assert query_response.status_code == 200
    query_body = query_response.json()
    assert query_body["answer"] == "This fund has stable long-term growth."
    assert query_body["confidence"] == 0.96
    assert query_body["sources"][0]["documentId"] == "doc-123"
    assert len(state["query_logs"]) == 1
    assert state["query_logs"][0]["fund_id"] == "fund-a"
    assert state["query_logs"][0]["conversation_id"] == "conv-full-flow"
    assert state["query_logs"][0]["question"] == "How is growth trend?"


def test_upload_with_real_pdf_file(client: TestClient, monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", "postgresql://test/test")
    monkeypatch.setattr(settings, "VOYAGE_API_KEY", "voyage-test-key")
    monkeypatch.setattr(rag, "get_async_session_local", lambda: _FakeSessionFactory())

    state: dict[str, object] = {
        "enqueued": [],
        "created_docs": [],
    }

    class _FakeDocument:
        id = "doc-real-pdf"
        title = "9698f6d9-caad-4798-a84a-6e34d7dce084.pdf"
        doc_type = "pdf"
        status = "processing"
        error_message = None
        uploaded_at = datetime.now(timezone.utc)

    class _FakeDocumentRepository:
        def __init__(self, session):
            self._session = session

        async def create(self, **kwargs):
            state["created_docs"].append(kwargs)
            return _FakeDocument()

    class _FakeIngestionQueue:
        async def enqueue(self, job):
            state["enqueued"].append(job)

    monkeypatch.setattr(rag, "DocumentRepository", _FakeDocumentRepository)
    monkeypatch.setattr(rag, "ingestion_queue", _FakeIngestionQueue())
    monkeypatch.setattr(
        rag,
        "save_document",
        lambda *args, **kwargs: (
            "doc-real-pdf",
            "default/RECORD-GROWTH-FUND/doc-real-pdf.pdf",
        ),
    )

    pdf_path = Path(__file__).resolve().parents[1] / "data" / "documents" / "default" / "RECORD-GROWTH-FUND" / "9698f6d9-caad-4798-a84a-6e34d7dce084.pdf"
    if not pdf_path.exists():
        pytest.skip(f"Fixture PDF not found: {pdf_path}")

    response = client.post(
        "/api/v1/funds/fund-a/documents",
        headers=_auth_headers(),
        files={"file": (pdf_path.name, pdf_path.read_bytes(), "application/pdf")},
    )

    assert response.status_code == 201
    body = response.json()
    assert body["documentId"] == "doc-real-pdf"
    assert body["title"] == "9698f6d9-caad-4798-a84a-6e34d7dce084.pdf"
    assert body["docType"] == "pdf"
    assert body["status"] == "processing"
    assert len(state["created_docs"]) == 1
    assert len(state["enqueued"]) == 1


def test_settings_accept_rag_database_url_alias(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.delenv("DATABASE_URL", raising=False)
    monkeypatch.setenv("RAG_DATABASE_URL", "postgresql://alias/test")

    alias_settings = Settings(_env_file=None)

    assert alias_settings.DATABASE_URL == "postgresql://alias/test"
