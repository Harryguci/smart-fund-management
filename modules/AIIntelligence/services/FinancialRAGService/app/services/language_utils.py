"""Language detection and resolution for RAG queries (Vietnamese-first)."""

from __future__ import annotations

import re

from app.core.config import settings

# Vietnamese letters with diacritics and đ/Đ
_VIETNAMESE_CHAR_RE = re.compile(
    r"["
    r"\u00C0-\u024F"
    r"\u1E00-\u1EFF"
    r"đĐ"
    r"]"
)


def contains_vietnamese(text: str) -> bool:
    """Return True if text includes Vietnamese-specific characters."""
    return bool(_VIETNAMESE_CHAR_RE.search(text or ""))


def _normalize_language_code(code: str | None) -> str | None:
    """Map locale codes (e.g. ``vi-VN``, ``en-US``) to ``vi`` or ``en``."""
    text = (code or "").strip().lower()
    if not text:
        return None
    if text == "vi" or text.startswith("vi-"):
        return "vi"
    if text == "en" or text.startswith("en-"):
        return "en"
    return None


def resolve_response_language(
    *,
    requested: str | None,
    question: str,
) -> str:
    """
    Choose response language with Vietnamese priority.

    - Explicit ``en`` or ``vi`` (or locale prefix) in the request is honored.
    - Otherwise use ``RAG_DEFAULT_LANGUAGE`` (default ``vi``).
    - When default is ``vi`` and the question contains Vietnamese text, keep ``vi``.
  """
    normalized = _normalize_language_code(requested)
    if normalized in ("en", "vi"):
        return normalized

    default = (settings.RAG_DEFAULT_LANGUAGE or "vi").strip().lower()
    if default not in ("en", "vi"):
        default = "vi"

    if default == "vi" or contains_vietnamese(question):
        return "vi"
    return default
