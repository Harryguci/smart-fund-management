"""Locale normalization for LLM responses."""

from __future__ import annotations


def normalize_language_code(code: str | None, *, default: str = "vi") -> str:
    """Map locale codes (e.g. ``vi-VN``, ``en-US``) to ``vi`` or ``en``."""
    if not code or not str(code).strip():
        return default
    raw = str(code).strip().lower().replace("_", "-")
    if raw.startswith("vi"):
        return "vi"
    if raw.startswith("en"):
        return "en"
    return default
