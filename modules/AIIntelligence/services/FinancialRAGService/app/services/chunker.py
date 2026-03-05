"""PDF text extraction and chunking."""

from pathlib import Path

import fitz  # PyMuPDF

from app.core.config import settings


def extract_text_from_pdf(path: Path) -> list[tuple[int, str]]:
    """
    Extract text from PDF, returning list of (page_number, text) per page.
    """
    doc = fitz.open(path)
    result: list[tuple[int, str]] = []
    for i in range(len(doc)):
        page = doc[i]
        text = page.get_text()
        if text.strip():
            result.append((i + 1, text))
    doc.close()
    return result


def chunk_text(
    text: str,
    chunk_size: int | None = None,
    overlap: int | None = None,
) -> list[str]:
    """
    Split text into overlapping chunks by token approximation (chars / 4).
    """
    size = chunk_size or settings.RAG_CHUNK_SIZE
    overlap_size = overlap or settings.RAG_CHUNK_OVERLAP
    # Approximate tokens: ~4 chars per token
    size_chars = size * 4
    overlap_chars = overlap_size * 4
    step = size_chars - overlap_chars

    text = text.strip()
    if not text:
        return []

    chunks: list[str] = []
    start = 0
    while start < len(text):
        end = start + size_chars
        chunk = text[start:end]
        # Try to break at sentence or word boundary
        if end < len(text):
            for sep in [". ", "\n\n", "\n", " "]:
                last = chunk.rfind(sep)
                if last > size_chars // 2:
                    chunk = chunk[: last + len(sep)]
                    break
        chunk = chunk.strip()
        if chunk:
            chunks.append(chunk)
        start += step
    return chunks


def extract_and_chunk_pdf(path: Path) -> list[tuple[int, str]]:
    """
    Extract text from PDF and chunk each page's content.
    Returns list of (page_number, chunk_text).
    """
    pages = extract_text_from_pdf(path)
    result: list[tuple[int, str]] = []
    for page_num, text in pages:
        chunks = chunk_text(text)
        for c in chunks:
            result.append((page_num, c))
    return result
