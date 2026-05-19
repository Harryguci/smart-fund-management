"""Document chunking: PDF extraction, cleaning, and token-aware splitting."""

from __future__ import annotations

import re
from pathlib import Path

import fitz  # PyMuPDF
from langchain_text_splitters import RecursiveCharacterTextSplitter

from app.core.config import settings
from app.services.text_preprocess import (
    clean_extracted_text,
    is_chunk_too_short,
    remove_repeated_headers_footers,
)

_PAGE_MARKER_RE = re.compile(r"--- page (\d+) ---")
_PAGE_MARKER_TEMPLATE = "\n\n--- page {page} ---\n\n"


def _get_splitter() -> RecursiveCharacterTextSplitter:
    """Return a token-aware text splitter (falls back to char-based sizing)."""
    try:
        return RecursiveCharacterTextSplitter.from_tiktoken_encoder(
            model_name="cl100k_base",
            chunk_size=settings.RAG_CHUNK_SIZE,
            chunk_overlap=settings.RAG_CHUNK_OVERLAP,
            # Vietnamese-friendly: paragraph and line breaks before Latin sentence boundaries
            separators=["\n\n", "\n", ". ", "; ", ": ", " ", ""],
        )
    except Exception:
        return RecursiveCharacterTextSplitter(
            chunk_size=settings.RAG_CHUNK_SIZE * 4,
            chunk_overlap=settings.RAG_CHUNK_OVERLAP * 4,
            separators=["\n\n", "\n", ". ", "; ", ": ", " ", ""],
            length_function=len,
        )


def _extract_page_text(page: fitz.Page) -> str:
    if settings.RAG_PDF_EXTRACTION_MODE == "blocks":
        blocks = page.get_text("blocks")
        parts: list[str] = []
        for block in sorted(blocks, key=lambda b: (b[1], b[0])):
            if len(block) >= 5 and isinstance(block[4], str) and block[4].strip():
                parts.append(block[4].strip())
        return "\n".join(parts)
    return page.get_text("text") or page.get_text()


def extract_text_from_pdf(path: Path) -> list[tuple[int, str]]:
    """Extract cleaned text per page from a PDF."""
    doc = fitz.open(path)
    pages: list[tuple[int, str]] = []
    try:
        for i in range(len(doc)):
            raw = _extract_page_text(doc[i])
            cleaned = clean_extracted_text(raw)
            if cleaned:
                pages.append((i + 1, cleaned))
    finally:
        doc.close()

    return remove_repeated_headers_footers(pages)


def _build_full_document_text(pages: list[tuple[int, str]]) -> str:
    parts: list[str] = []
    for page_num, text in pages:
        parts.append(_PAGE_MARKER_TEMPLATE.format(page=page_num))
        parts.append(text)
    return "".join(parts).strip()


def _page_for_chunk(chunk: str, default_page: int = 1) -> int:
    matches = list(_PAGE_MARKER_RE.finditer(chunk))
    if matches:
        return int(matches[-1].group(1))
    return default_page


def _strip_page_markers(text: str) -> str:
    return _PAGE_MARKER_RE.sub("", text).strip()


def chunk_text(text: str) -> list[str]:
    """Split document text into overlapping chunks."""
    splitter = _get_splitter()
    return splitter.split_text(text)


def format_chunk_for_storage(*, title: str, page: int, body: str) -> str:
    """Prefix chunk with document metadata for better retrieval embeddings."""
    clean_body = _strip_page_markers(body)
    return f"Document: {title}\nPage: {page}\n---\n{clean_body}"


def extract_and_chunk_pdf(path: Path, *, title: str = "document.pdf") -> list[tuple[int, str]]:
    """
    Extract text from PDF, chunk across the full document (cross-page), and prefix metadata.

    Returns list of (page_number, chunk_text).
    """
    pages = extract_text_from_pdf(path)
    if not pages:
        return []

    full_text = _build_full_document_text(pages)
    raw_chunks = chunk_text(full_text)

    result: list[tuple[int, str]] = []
    for chunk in raw_chunks:
        if is_chunk_too_short(chunk):
            continue
        page = _page_for_chunk(chunk)
        stored = format_chunk_for_storage(title=title, page=page, body=chunk)
        result.append((page, stored))

    return result
