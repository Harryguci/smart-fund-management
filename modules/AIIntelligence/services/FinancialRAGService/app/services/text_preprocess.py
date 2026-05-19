"""Text cleaning for PDF extraction before chunking and embedding."""

from __future__ import annotations

import re
import unicodedata
from collections import Counter

from app.core.config import settings

_HYPHEN_BREAK_RE = re.compile(r"(\w)-\s*\n\s*(\w)", re.UNICODE)
_WHITESPACE_RE = re.compile(r"[ \t]+")
_MULTI_NEWLINE_RE = re.compile(r"\n{3,}")
_PAGE_MARKER_RE = re.compile(r"--- page \d+ ---")


def normalize_unicode(text: str) -> str:
    """
    Compose Unicode to NFC so Vietnamese diacritics (ế, ữ, đ, …) are preserved.

    Do not strip combining marks — that destroys Vietnamese text for embeddings and LLM context.
    """
    return unicodedata.normalize("NFC", text or "")


def clean_extracted_text(text: str) -> str:
    """Normalize whitespace and fix common PDF extraction artifacts."""
    if not text:
        return ""

    text = normalize_unicode(text)
    text = text.replace("\r\n", "\n").replace("\r", "\n")
    text = _HYPHEN_BREAK_RE.sub(r"\1\2", text)
    text = _WHITESPACE_RE.sub(" ", text)
    text = _MULTI_NEWLINE_RE.sub("\n\n", text)
    return text.strip()


def remove_repeated_headers_footers(pages: list[tuple[int, str]]) -> list[tuple[int, str]]:
    """
    Drop lines that repeat on more than half of pages (likely headers/footers).
    """
    if len(pages) < 3:
        return pages

    line_page_counts: Counter[str] = Counter()
    page_lines: list[list[str]] = []

    for _page_num, text in pages:
        lines = [ln.strip() for ln in text.split("\n") if ln.strip()]
        page_lines.append(lines)
        unique_lines = set(lines)
        for line in unique_lines:
            if len(line) >= 8:
                line_page_counts[line] += 1

    threshold = max(2, len(pages) // 2)
    repeated = {line for line, count in line_page_counts.items() if count >= threshold}

    cleaned_pages: list[tuple[int, str]] = []
    for (page_num, _text), lines in zip(pages, page_lines):
        filtered = [ln for ln in lines if ln not in repeated]
        cleaned_pages.append((page_num, "\n".join(filtered)))

    return cleaned_pages


def is_chunk_too_short(text: str) -> bool:
    """Return True when chunk body is below configured minimum length."""
    body = text
    if "---\n" in text:
        body = text.split("---\n", 1)[-1]
    body = _PAGE_MARKER_RE.sub("", body).strip()
    return len(body) < settings.RAG_MIN_CHUNK_CHARS
