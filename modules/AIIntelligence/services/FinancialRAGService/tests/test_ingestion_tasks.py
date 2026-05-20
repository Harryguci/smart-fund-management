import asyncio

from billiard.exceptions import SoftTimeLimitExceeded

from app.tasks import ingestion_tasks


def test_ingest_document_task_marks_failed_on_soft_timeout(monkeypatch):
    captured: dict[str, str] = {}

    async def _raise_timeout(**kwargs):
        raise SoftTimeLimitExceeded()

    async def _fake_mark_document_failed(*, doc_id: str, error_message: str):
        captured["doc_id"] = doc_id
        captured["error_message"] = error_message

    monkeypatch.setattr(ingestion_tasks, "_ingest_document_async", _raise_timeout)
    monkeypatch.setattr(ingestion_tasks, "_mark_document_failed", _fake_mark_document_failed)

    result = ingestion_tasks.ingest_document_task(
        doc_id="doc-1",
        fund_id="fund-a",
        tenant_id="tenant-a",
        title="annual-report.pdf",
        storage_path="tenant-a/fund-a/doc-1.pdf",
    )

    assert result["success"] is False
    assert "soft time limit" in result["error"].lower()
    assert captured["doc_id"] == "doc-1"
    assert "soft time limit" in captured["error_message"].lower()


def test_embed_texts_in_batches_splits_requests(monkeypatch):
    calls: list[list[str]] = []

    async def _fake_embed_texts(batch: list[str]) -> list[list[float]]:
        calls.append(batch)
        return [[float(len(text))] for text in batch]

    from app.services import embedding_service

    monkeypatch.setattr(embedding_service, "embed_texts", _fake_embed_texts)

    result = asyncio.run(
        embedding_service.embed_texts_in_batches(
            ["a", "bb", "ccc", "dddd", "eeeee"],
            batch_size=2,
        )
    )

    assert calls == [["a", "bb"], ["ccc", "dddd"], ["eeeee"]]
    assert result == [[1.0], [2.0], [3.0], [4.0], [5.0]]
