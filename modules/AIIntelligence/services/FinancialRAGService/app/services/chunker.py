"""Document chunking using LangChain text splitters.

Replaces the previous character-count-approximation chunker with
LangChain's RecursiveCharacterTextSplitter for smarter boundary-aware splitting.
"""

from pathlib import Path

import fitz  # PyMuPDF
from langchain_text_splitters import RecursiveCharacterTextSplitter

from app.core.config import settings


def _get_splitter() -> RecursiveCharacterTextSplitter:
    """Return a configured text splitter instance."""
    # Convert token-based sizes to character estimates (~4 chars/token)
    chunk_size_chars = settings.RAG_CHUNK_SIZE * 4
    chunk_overlap_chars = settings.RAG_CHUNK_OVERLAP * 4

    return RecursiveCharacterTextSplitter(
        chunk_size=chunk_size_chars,
        chunk_overlap=chunk_overlap_chars,
        separators=["\n\n", "\n", ". ", " ", ""],
        length_function=len,
    )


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


def chunk_text(text: str) -> list[str]:
    """
    Split text into overlapping chunks using LangChain's
    RecursiveCharacterTextSplitter.
    """
    splitter = _get_splitter()
    return splitter.split_text(text)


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
