"""Service-to-service endpoints for distributed ingestion workers."""

from __future__ import annotations

from pathlib import Path

from fastapi import APIRouter, Depends, Header, HTTPException
from fastapi.responses import FileResponse

from app.core.config import settings
from app.db.repositories.document_repository import DocumentRepository
from app.db.session import get_async_session_local
from app.services.document_fetch import INTERNAL_KEY_HEADER

router = APIRouter()


def _require_internal_service_key(
    x_rag_internal_key: str | None = Header(default=None, alias=INTERNAL_KEY_HEADER),
) -> None:
    expected = settings.RAG_INTERNAL_SERVICE_KEY
    if not expected:
        raise HTTPException(
            status_code=503,
            detail="Internal document API is not enabled on this host.",
        )
    if not x_rag_internal_key or x_rag_internal_key != expected:
        raise HTTPException(status_code=401, detail="Invalid internal service key.")


@router.get(
    "/documents/{doc_id}/file",
    dependencies=[Depends(_require_internal_service_key)],
    tags=["internal"],
)
async def get_document_file(doc_id: str):
    """Return the raw PDF bytes for a document stored on this API host."""
    session_factory = get_async_session_local()
    if session_factory is None:
        raise HTTPException(status_code=503, detail="Database not configured.")

    async with session_factory() as session:
        repo = DocumentRepository(session)
        doc = await repo.get_by_id(doc_id)
        if doc is None:
            raise HTTPException(status_code=404, detail="Document not found.")

        full_path = Path(settings.STORAGE_BASE_PATH) / doc.storage_path
        if not full_path.is_file():
            raise HTTPException(status_code=404, detail="Document file not found on disk.")

        return FileResponse(
            path=full_path,
            media_type="application/pdf",
            filename=doc.title or f"{doc_id}.pdf",
        )
