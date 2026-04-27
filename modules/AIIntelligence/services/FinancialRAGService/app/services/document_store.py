"""Local filesystem storage for uploaded PDF documents."""

from pathlib import Path
from uuid import uuid4

from app.core.config import settings


def get_storage_base() -> Path:
    """Return the base storage path, creating it if needed."""
    base = Path(settings.STORAGE_BASE_PATH)
    base.mkdir(parents=True, exist_ok=True)
    return base


def save_document(
    fund_id: str,
    content: bytes,
    original_filename: str,
    *,
    tenant_id: str,
) -> tuple[str, str]:
    """
    Save a PDF document to local storage.

    Returns:
        Tuple of (document_id, storage_path_relative) e.g. ("uuid", "fundId/uuid.pdf")
    """
    doc_id = str(uuid4())
    base = get_storage_base()
    fund_dir = base / tenant_id / fund_id if settings.STORAGE_TENANT_ISOLATION else base / fund_id
    fund_dir.mkdir(parents=True, exist_ok=True)
    ext = Path(original_filename).suffix or ".pdf"
    filename = f"{doc_id}{ext}"
    full_path = fund_dir / filename
    full_path.write_bytes(content)
    if settings.STORAGE_TENANT_ISOLATION:
        storage_path_rel = f"{tenant_id}/{fund_id}/{filename}"
    else:
        storage_path_rel = f"{fund_id}/{filename}"
    return doc_id, storage_path_rel


def get_document_path(fund_id: str, storage_path: str) -> Path | None:
    """Resolve the full path for a stored document."""
    base = get_storage_base()
    path = base / fund_id / Path(storage_path).name
    if path.exists():
        return path
    return None


def delete_document(storage_rel_path: str) -> bool:
    """Delete a document file by its storage path (relative)."""
    base = get_storage_base()
    # storage_rel_path might be like "fundId/docId.pdf"
    full = base / storage_rel_path
    if full.exists() and full.is_file():
        full.unlink()
        return True
    return False
