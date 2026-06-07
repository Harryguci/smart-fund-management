from __future__ import annotations

import pytest

from app.core.config import settings
from app.services import rag_service
from app.services.web_search_service import WebSearchResult


class _FakeChunk:
    def __init__(self, content: str, page: int = 1, chunk_id: str = "chunk-1"):
        self.content = content
        self.page = page
        self.id = chunk_id


class _FakeDoc:
    def __init__(self, doc_id: str = "doc-1", title: str = "Q1 Report"):
        self.id = doc_id
        self.title = title


class _FakeChunkRepository:
    def __init__(self, session):
        self.session = session

    async def search_similar(self, **kwargs):
        return [(_FakeChunk("Local facts about fund performance."), _FakeDoc(), 0.15)]


class _EmptyChunkRepository:
    def __init__(self, session):
        self.session = session

    async def search_similar(self, **kwargs):
        return []


class _FakeSearchClient:
    def __init__(self):
        self.calls: list[dict] = []

    async def search(self, query: str, *, max_results: int | None = None, freshness: str | None = None):
        self.calls.append(
            {
                "query": query,
                "max_results": max_results,
                "freshness": freshness,
            }
        )
        return [
            WebSearchResult(
                title="Market update",
                link="https://example.com/update",
                snippet="The latest market update mentions the fund.",
                display_link="example.com",
                published_at="2026-05-14T00:00:00Z",
            )
        ]


@pytest.mark.anyio
async def test_query_fund_can_merge_local_and_web_sources(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "BRAVE_API_KEY", "test-key")
    monkeypatch.setattr(settings, "BRAVE_SEARCH_BASE_URL", "https://api.search.brave.com/res/v1/web/search")
    monkeypatch.setattr(settings, "WEB_SEARCH_PROVIDER", "brave")
    monkeypatch.setattr(settings, "WEB_SEARCH_DATE_RESTRICT", "pm")
    monkeypatch.setattr(settings, "RAG_TOP_K", 5)
    monkeypatch.setattr(rag_service, "ChunkRepository", _FakeChunkRepository)

    fake_search_client = _FakeSearchClient()
    monkeypatch.setattr(rag_service, "get_web_search_client", lambda: fake_search_client)

    async def _fake_embed_text(question: str):
        return [0.1, 0.2, 0.3]

    async def _fake_generate_answer(
        question: str,
        context_chunks: list[str],
        language: str = "en",
        **kwargs,
    ):
        assert any("Local fund document" in chunk for chunk in context_chunks)
        assert any("Web search result" in chunk for chunk in context_chunks)
        return "Merged answer"

    monkeypatch.setattr(rag_service, "embed_text", _fake_embed_text)
    monkeypatch.setattr(rag_service, "generate_answer", _fake_generate_answer)

    answer, confidence, sources = await rag_service.query_fund(
        fund_id="fund-a",
        tenant_id="tenant-a",
        question="What is the latest outlook?",
        session=object(),
        language="en",
        query_context={"fundName": "Alpha Fund", "symbols": ["AAPL"]},
        use_web_search=True,
        web_search_freshness="d7",
        web_search_max_results=3,
    )

    assert answer == "Merged answer"
    assert confidence > 0.0
    assert len(sources) == 2
    assert sources[0]["sourceType"] == "document"
    assert sources[1]["sourceType"] == "web"
    assert fake_search_client.calls[0]["freshness"] == "d7"
    assert "Alpha Fund" in fake_search_client.calls[0]["query"]


@pytest.mark.anyio
async def test_query_fund_uses_web_sources_when_local_is_empty(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "BRAVE_API_KEY", "test-key")
    monkeypatch.setattr(settings, "BRAVE_SEARCH_BASE_URL", "https://api.search.brave.com/res/v1/web/search")
    monkeypatch.setattr(settings, "WEB_SEARCH_PROVIDER", "brave")
    monkeypatch.setattr(rag_service, "ChunkRepository", _EmptyChunkRepository)

    fake_search_client = _FakeSearchClient()
    monkeypatch.setattr(rag_service, "get_web_search_client", lambda: fake_search_client)

    async def _fake_embed_text(question: str):
        return [0.1, 0.2, 0.3]

    async def _fake_generate_answer(
        question: str,
        context_chunks: list[str],
        language: str = "en",
        **kwargs,
    ):
        assert len(context_chunks) == 1
        return "Web only answer"

    monkeypatch.setattr(rag_service, "embed_text", _fake_embed_text)
    monkeypatch.setattr(rag_service, "generate_answer", _fake_generate_answer)

    answer, confidence, sources = await rag_service.query_fund(
        fund_id="fund-a",
        tenant_id="tenant-a",
        question="Latest news?",
        session=object(),
        language="en",
        query_context={"webSearchQuery": "Alpha Fund latest news"},
        use_web_search=True,
        web_search_query="Alpha Fund latest news",
        web_search_freshness="d7",
        web_search_max_results=1,
    )

    assert answer == "Web only answer"
    assert confidence > 0.0
    assert len(sources) == 1
    assert sources[0]["sourceType"] == "web"
    assert fake_search_client.calls[0]["query"] == "Alpha Fund latest news"


@pytest.mark.anyio
async def test_query_fund_reports_similarity_not_distance(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(rag_service, "ChunkRepository", _FakeChunkRepository)

    async def _fake_embed_text(question: str):
        return [0.1, 0.2, 0.3]

    async def _fake_generate_answer(question, context_chunks, language="en", **kwargs):
        return "Answer"

    monkeypatch.setattr(rag_service, "embed_text", _fake_embed_text)
    monkeypatch.setattr(rag_service, "generate_answer", _fake_generate_answer)

    _answer, _confidence, sources = await rag_service.query_fund(
        fund_id="fund-a",
        tenant_id="tenant-a",
        question="Performance?",
        session=object(),
    )

    assert sources[0]["score"] == 0.85
    assert sources[0]["distance"] == 0.15


@pytest.mark.anyio
async def test_query_fund_skips_etl_when_document_focus(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "ETL_DATABASE_URL", "postgresql://example")
    monkeypatch.setattr(rag_service, "ChunkRepository", _FakeChunkRepository)

    etl_called = False

    async def _fake_structured_context(**kwargs):
        nonlocal etl_called
        etl_called = True
        return (["[Structured ETL]"], [{"sourceType": "structured"}])

    async def _fake_embed_text(question: str):
        return [0.1, 0.2, 0.3]

    async def _fake_generate_answer(question, context_chunks, language="en", **kwargs):
        assert kwargs.get("document_focus") is True
        return "Doc answer"

    monkeypatch.setattr(rag_service, "build_structured_context", _fake_structured_context)
    monkeypatch.setattr(rag_service, "embed_text", _fake_embed_text)
    monkeypatch.setattr(rag_service, "generate_answer", _fake_generate_answer)

    answer, _confidence, sources = await rag_service.query_fund(
        fund_id="fund-a",
        tenant_id="tenant-a",
        question="What does the prospectus say about fees?",
        session=object(),
        document_focus=True,
    )

    assert answer == "Doc answer"
    assert etl_called is False
    assert len(sources) == 1


@pytest.mark.anyio
async def test_query_fund_requests_more_etl_snapshots_for_prompt(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "ETL_DATABASE_URL", "postgresql://example")
    monkeypatch.setattr(rag_service, "ChunkRepository", _EmptyChunkRepository)

    captured: dict[str, object] = {}

    async def _fake_structured_context(**kwargs):
        captured.update(kwargs)
        return (["[Structured ETL]"], [{"sourceType": "structured"}])

    async def _fake_embed_text(question: str):
        return [0.1, 0.2, 0.3]

    async def _fake_generate_answer(question, context_chunks, language="en", **kwargs):
        assert "[Structured ETL]" in context_chunks[0]
        return "ETL answer"

    monkeypatch.setattr(rag_service, "build_structured_context", _fake_structured_context)
    monkeypatch.setattr(rag_service, "embed_text", _fake_embed_text)
    monkeypatch.setattr(rag_service, "generate_answer", _fake_generate_answer)

    answer, _confidence, sources = await rag_service.query_fund(
        fund_id="fund-a",
        tenant_id="tenant-a",
        question="What changed recently?",
        session=object(),
    )

    assert answer == "ETL answer"
    assert captured.get("max_snapshots") == 5
    assert len(sources) == 1


def test_is_document_focus_reads_context_flags():
    assert rag_service.is_document_focus({"focus": "documents"}) is True
    assert rag_service.is_document_focus({"documentOnly": True}) is True
    assert rag_service.is_document_focus({"focus": "hybrid"}) is False
