"""Celery task for distributed document ingestion.

Handles PDF chunking, embedding, and persistence in a background worker.
This is horizontally scalable - run multiple workers across containers/nodes.
"""

from __future__ import annotations

import logging
from pathlib import Path

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.db.repositories.document_repository import DocumentRepository
from app.db.session import get_async_session_local
from app.services.chunker import extract_and_chunk_pdf
from app.services.embedding_service import embed_texts
from app.tasks import celery_app

logger = logging.getLogger(__name__)


@celery_app.task(
    bind=True,
    max_retries=3,
    default_retry_delay=30,  # Wait 30s before retry
    acks_late=True,
    name="ingest_document",
)
def ingest_document_task(
    self,
    doc_id: str,
    fund_id: str,
    tenant_id: str,
    title: str,
    storage_path: str,
) -> dict:
    """
    Ingest a PDF document: extract text, chunk, embed, persist chunks.

    This is a Celery task that runs in background workers. It connects to the
    database directly (not through FastAPI), so it can run in separate
    container instances for horizontal scaling.

    Returns a dict with success status and metadata.
    """
    import asyncio

    result = asyncio.run(
        _ingest_document_async(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=tenant_id,
            title=title,
            storage_path=storage_path,
        )
    )
    return result


async def _ingest_document_async(
    *,
    doc_id: str,
    fund_id: str,
    tenant_id: str,
    title: str,
    storage_path: str,
) -> dict:
    """Async implementation of document ingestion."""
    logger.info(
        "Starting ingestion for doc_id=%s fund_id=%s title=%s",
        doc_id,
        fund_id,
        title,
    )

    session_factory = get_async_session_local()
    if session_factory is None:
        error_msg = "Database not configured"
        logger.error(error_msg)
        return {"success": False, "error": error_msg}

    base = Path(settings.STORAGE_BASE_PATH)
    full_path = base / storage_path
    if not full_path.exists():
        error_msg = f"Document file not found: {full_path}"
        logger.error(error_msg)
        return {"success": False, "error": error_msg}

    chunks_with_pages = extract_and_chunk_pdf(full_path)
    if not chunks_with_pages:
        logger.warning("No text extracted from %s", full_path)
        # Document recorded but no chunks - still mark as ready
        async with session_factory() as session:
            repo = DocumentRepository(session)
            await repo.mark_ready(doc_id)
        return {"success": True, "chunks_count": 0, "note": "No text extracted"}

    chunk_texts = [c[1] for c in chunks_with_pages]
    try:
        embeddings = await embed_texts(chunk_texts)
    except Exception as e:
        import traceback
        error_msg = f"Embedding failed: {e}\n{traceback.format_exc()}"
        logger.error(error_msg)
        # Also write to a known scratch file for easy inspection
        with open("e:/Finace/SmartFund/modules/AIIntelligence/services/FinancialRAGService/ingestion_error.log", "w", encoding="utf-8") as f:
            f.write(error_msg)
        async with session_factory() as session:
            repo = DocumentRepository(session)
            await repo.mark_failed(doc_id, error_msg[:1000]) # Truncate for DB
        return {"success": False, "error": error_msg}

    if not embeddings:
        error_msg = "Embedding service returned no results"
        logger.error(error_msg)
        async with session_factory() as session:
            repo = DocumentRepository(session)
            await repo.mark_failed(doc_id, error_msg)
        return {"success": False, "error": error_msg}

    async with session_factory() as session:
        chunk_data = [
            (page, content, emb)
            for (page, content), emb in zip(chunks_with_pages, embeddings)
        ]
        chunk_repo = ChunkRepository(session)
        try:
            await chunk_repo.insert_many(document_id=doc_id, chunks=chunk_data)
        except Exception as e:
            import traceback
            db_error_msg = f"Database insert failed: {e}\n{traceback.format_exc()}"
            logger.error(db_error_msg)
            with open("e:/Finace/SmartFund/modules/AIIntelligence/services/FinancialRAGService/ingestion_error.log", "a", encoding="utf-8") as f:
                f.write("\n" + db_error_msg)
            # Re-raise or handle as failed document
            repo = DocumentRepository(session)
            await repo.mark_failed(doc_id, f"DB error: {e}"[:1000])
            return {"success": False, "error": db_error_msg}

        doc_repo = DocumentRepository(session)
        await doc_repo.mark_ready(doc_id)

    logger.info(
        "Ingested %d chunks for document %s", len(chunk_data), doc_id
    )
    return {"success": True, "chunks_count": len(chunk_data)}
