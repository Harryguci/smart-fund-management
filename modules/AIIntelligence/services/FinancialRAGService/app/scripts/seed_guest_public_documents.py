"""
Seed a minimal public fund document for guest RAG on the landing page.

Usage (inside the API container after rebuild):
  python -m app.scripts.seed_guest_public_documents --wait
  python -m app.scripts.seed_guest_public_documents --fund-id fund-alpha-growth --wait
"""

from __future__ import annotations

import argparse
import asyncio
import logging
import sys
from app.core.config import settings
from app.db.repositories.document_repository import DocumentRepository
from app.db.session import get_async_session_local
from app.services.document_store import save_document
from app.services.ingestion_queue import IngestionJob
from app.services.runtime import ingestion_queue
from app.tasks.ingestion_tasks import _ingest_document_async

logger = logging.getLogger(__name__)


def build_sample_pdf() -> bytes:
    """Build a PDF PyMuPDF can extract (hand-written PDF bytes often fail)."""
    import fitz

    doc = fitz.open()
    page = doc.new_page()
    page.insert_text(
        (72, 72),
        (
            "Alpha Growth Fund — public factsheet (guest demo)\n\n"
            "Strategy: long-term equity growth with diversified Vietnam and regional exposure.\n"
            "Risk: moderate. Investors should review NAV history and prospectus before subscribing.\n"
            "This document is indexed for anonymous guest Q&A on the SmartFund landing page."
        ),
        fontsize=11,
    )
    return doc.tobytes()


async def _get_document(doc_id: str):
    session_factory = get_async_session_local()
    async with session_factory() as session:
        repo = DocumentRepository(session)
        return await repo.get_by_id(doc_id)


async def _wait_until_ready(doc_id: str, *, timeout_seconds: int = 120) -> bool:
    for _ in range(timeout_seconds):
        doc = await _get_document(doc_id)
        if doc and doc.status == "ready":
            return True
        if doc and doc.status == "failed":
            raise RuntimeError(doc.error_message or "Ingestion failed")
        await asyncio.sleep(1)
    return False


async def _run(fund_id: str, tenant_id: str, wait: bool) -> None:
    session_factory = get_async_session_local()
    if not session_factory:
        raise RuntimeError("DATABASE_URL is not configured.")

    ai_issues = (
        settings.validate_embedding_provider_config()
        + settings.validate_llm_provider_config()
    )
    if ai_issues:
        raise RuntimeError(f"AI not configured: {', '.join(ai_issues)}")

    title = "guest-public-factsheet.pdf"
    pdf_bytes = build_sample_pdf()
    doc_id, storage_path = save_document(fund_id, pdf_bytes, title, tenant_id=tenant_id)

    async with session_factory() as session:
        repo = DocumentRepository(session)
        await repo.create(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=tenant_id,
            title=title,
            storage_path=storage_path,
            doc_type="pdf",
            status="processing",
            uploaded_by="seed-guest",
        )

    print(f"Created document fund={fund_id} doc_id={doc_id}")

    if wait:
        print("Running ingestion inline…")
        result = await _ingest_document_async(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=tenant_id,
            title=title,
            storage_path=storage_path,
        )
        if isinstance(result, dict) and not result.get("success", True):
            raise RuntimeError(result.get("error", "Ingestion failed"))
        if await _wait_until_ready(doc_id):
            print(f"Ready. Guest chat can use fund {fund_id}.")
            return
        raise RuntimeError("Timed out waiting for document to become ready.")

    await ingestion_queue.enqueue(
        IngestionJob(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=tenant_id,
            title=title,
            storage_path=storage_path,
        )
    )
    print("Enqueued for Celery worker. Refresh the public page in ~1–2 minutes.")


def main() -> int:
    parser = argparse.ArgumentParser(description="Seed public guest RAG documents")
    parser.add_argument("--fund-id", default="fund-alpha-growth")
    parser.add_argument("--tenant-id", default=settings.DEFAULT_TENANT_ID)
    parser.add_argument(
        "--wait",
        action="store_true",
        help="Run ingestion inline and wait until status=ready",
    )
    args = parser.parse_args()

    logging.basicConfig(level=logging.INFO)
    try:
        asyncio.run(_run(args.fund_id, args.tenant_id, args.wait))
    except Exception as exc:
        print(f"Seed failed: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
