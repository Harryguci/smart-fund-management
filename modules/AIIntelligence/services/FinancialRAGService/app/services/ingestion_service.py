"""Document ingestion: chunk, embed, persist."""

import logging
from pathlib import Path

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.db.repositories.document_repository import DocumentRepository
from app.services.chunker import extract_and_chunk_pdf
from app.services.embedding_service import embed_texts

logger = logging.getLogger(__name__)


async def ingest_document(
    *,
    doc_id: str,
    fund_id: str,
    title: str,
    storage_path: str,
    session,
) -> bool:
    """
    Ingest a PDF: extract text, chunk, embed, persist chunks.
    Assumes document metadata already in DB and file at storage_path.
    """
    base = Path(settings.STORAGE_BASE_PATH)
    full_path = base / storage_path
    if not full_path.exists():
        logger.error("Document file not found: %s", full_path)
        return False

    chunks_with_pages = extract_and_chunk_pdf(full_path)
    if not chunks_with_pages:
        logger.warning("No text extracted from %s", full_path)
        return True  # Document recorded but no chunks

    chunk_texts = [c[1] for c in chunks_with_pages]
    embeddings = await embed_texts(chunk_texts)
    if not embeddings:
        logger.error("Embedding service unavailable (OPENAI_API_KEY?)")
        return False

    chunk_data = [
        (page, content, emb)
        for (page, content), emb in zip(chunks_with_pages, embeddings)
    ]
    repo = ChunkRepository(session)
    await repo.insert_many(document_id=doc_id, chunks=chunk_data)
    logger.info("Ingested %d chunks for document %s", len(chunk_data), doc_id)
    return True
