"""Celery task for distributed document ingestion.

Handles PDF chunking, embedding, and persistence in a background worker.
This is horizontally scalable - run multiple workers across containers/nodes.
"""

from __future__ import annotations

import logging
from pathlib import Path

from billiard.exceptions import SoftTimeLimitExceeded

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.db.repositories.document_repository import DocumentRepository
from app.db.session import get_async_session_local
from app.services.chunker import extract_and_chunk_pdf
from app.services.document_fetch import fetch_document_to_temp
from app.services.embedding_service import embed_texts_in_batches
from app.tasks import celery_app

logger = logging.getLogger(__name__)


@celery_app.task(
    bind=True,
    max_retries=3,
    default_retry_delay=30,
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

    Returns a dict with success status and metadata.
    """
    import asyncio

    try:
        return asyncio.run(
            _ingest_document_async(
                doc_id=doc_id,
                fund_id=fund_id,
                tenant_id=tenant_id,
                title=title,
                storage_path=storage_path,
            )
        )
    except SoftTimeLimitExceeded:
        error_msg = (
            "Document ingestion exceeded the Celery soft time limit "
            f"({settings.CELERY_TASK_SOFT_TIME_LIMIT_SECONDS}s)."
        )
        logger.error(
            "%s doc_id=%s fund_id=%s title=%s",
            error_msg,
            doc_id,
            fund_id,
            title,
            exc_info=True,
        )
        asyncio.run(_mark_document_failed(doc_id=doc_id, error_message=error_msg))
        return {"success": False, "error": error_msg}
    except Exception as exc:
        error_msg = f"Document ingestion failed unexpectedly: {exc}"
        logger.error(
            "%s doc_id=%s fund_id=%s title=%s",
            error_msg,
            doc_id,
            fund_id,
            title,
            exc_info=True,
        )
        asyncio.run(_mark_document_failed(doc_id=doc_id, error_message=error_msg))
        return {"success": False, "error": error_msg}


async def _mark_document_failed(*, doc_id: str, error_message: str) -> None:
    session_factory = get_async_session_local()
    if session_factory is None:
        logger.error(
            "Unable to mark document %s as failed because database is not configured",
            doc_id,
        )
        return

    async with session_factory() as session:
        repo = DocumentRepository(session)
        await repo.mark_failed(doc_id, error_message)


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
    temp_path: Path | None = None
    if not full_path.exists():
        temp_path = await fetch_document_to_temp(doc_id)
        if temp_path is not None:
            full_path = temp_path
        else:
            error_msg = (
                f"Document file not found locally ({base / storage_path}) "
                "and remote fetch is not configured or failed."
            )
            logger.error(error_msg)
            async with session_factory() as session:
                repo = DocumentRepository(session)
                await repo.mark_failed(doc_id, error_msg[:1000])
            return {"success": False, "error": error_msg}

    try:
        logger.info("Extracting PDF text for doc_id=%s from %s", doc_id, full_path)
        chunks_with_pages = extract_and_chunk_pdf(full_path, title=title)
        if not chunks_with_pages:
            error_msg = "No extractable text from PDF after cleaning and chunking"
            logger.warning("%s: %s", error_msg, full_path)
            async with session_factory() as session:
                repo = DocumentRepository(session)
                await repo.mark_failed(doc_id, error_msg[:1000])
            return {"success": False, "error": error_msg, "chunks_count": 0}

        chunk_texts = [c[1] for c in chunks_with_pages]
        logger.info(
            "Extracted %d chunks for doc_id=%s; starting embedding in batches of %d",
            len(chunk_texts),
            doc_id,
            settings.RAG_EMBEDDING_BATCH_SIZE,
        )
        try:
            embeddings = await embed_texts_in_batches(
                chunk_texts,
                batch_size=settings.RAG_EMBEDDING_BATCH_SIZE,
            )
        except Exception as e:
            error_msg = f"Embedding failed: {e}"
            logger.exception(error_msg)
            async with session_factory() as session:
                repo = DocumentRepository(session)
                await repo.mark_failed(doc_id, error_msg[:1000])
            return {"success": False, "error": error_msg}

        if not embeddings or len(embeddings) != len(chunk_texts):
            error_msg = "Embedding service returned incomplete results"
            logger.error(error_msg)
            async with session_factory() as session:
                repo = DocumentRepository(session)
                await repo.mark_failed(doc_id, error_msg)
            return {"success": False, "error": error_msg}

        async with session_factory() as session:
            chunk_repo = ChunkRepository(session)
            await chunk_repo.delete_by_document_id(doc_id)

            chunk_data = [
                (page, content, emb)
                for (page, content), emb in zip(chunks_with_pages, embeddings)
            ]
            try:
                await chunk_repo.insert_many(document_id=doc_id, chunks=chunk_data)
            except Exception as e:
                db_error_msg = f"Database insert failed: {e}"
                logger.exception(db_error_msg)
                doc_repo = DocumentRepository(session)
                await doc_repo.mark_failed(doc_id, f"DB error: {e}"[:1000])
                return {"success": False, "error": db_error_msg}

            doc_repo = DocumentRepository(session)
            await doc_repo.mark_ready(doc_id)

        logger.info("Ingested %d chunks for document %s", len(chunk_data), doc_id)
        return {"success": True, "chunks_count": len(chunk_data)}
    finally:
        if temp_path is not None and temp_path.exists():
            temp_path.unlink(missing_ok=True)
