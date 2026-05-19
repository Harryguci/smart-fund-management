"""Fetch uploaded PDFs from the RAG API host when workers run on another machine."""

from __future__ import annotations

import logging
import tempfile
from pathlib import Path

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)

INTERNAL_KEY_HEADER = "X-RAG-Internal-Key"


async def fetch_document_to_temp(doc_id: str) -> Path | None:
    """
    Download a document from the financial-rag-api internal endpoint.

    Returns a temp file path, or None when remote fetch is not configured or fails.
    """
    base = (settings.RAG_INTERNAL_API_BASE_URL or "").rstrip("/")
    key = settings.RAG_INTERNAL_SERVICE_KEY or ""
    if not base or not key:
        return None

    url = f"{base}/internal/v1/documents/{doc_id}/file"
    timeout = settings.RAG_INTERNAL_API_TIMEOUT_SECONDS

    try:
        async with httpx.AsyncClient(timeout=timeout) as client:
            response = await client.get(url, headers={INTERNAL_KEY_HEADER: key})
            response.raise_for_status()
            content = response.content
    except Exception as exc:
        logger.error("Failed to fetch document %s from %s: %s", doc_id, url, exc)
        return None

    if not content:
        logger.error("Empty document payload for doc_id=%s from %s", doc_id, url)
        return None

    suffix = ".pdf"
    tmp = tempfile.NamedTemporaryFile(delete=False, suffix=suffix, prefix=f"rag-{doc_id}-")
    tmp.write(content)
    tmp.close()
    return Path(tmp.name)
