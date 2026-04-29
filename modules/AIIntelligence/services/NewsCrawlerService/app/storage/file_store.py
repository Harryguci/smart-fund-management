"""Physical JSON file storage for crawled articles.

Directory layout::

    {FILE_STORAGE_PATH}/
    └── YYYY/
        └── MM/
            └── DD/
                └── {slug}-{short_id}.json

Each file contains the full serialised ArticleDetail as JSON.
"""

from __future__ import annotations

import hashlib
import json
import logging
import re
from datetime import datetime
from pathlib import Path
from typing import Optional

from app.core.config import settings

logger = logging.getLogger(__name__)

_RE_SLUG_STRIP = re.compile(r"[^a-z0-9]+")


def _make_slug(title: str, max_len: int = 60) -> str:
    """Convert article title to a filesystem-safe slug."""
    slug = title.lower()
    slug = slug.replace("đ", "d")
    # Remove Vietnamese diacritics (best-effort via ASCII approximation)
    import unicodedata
    slug = unicodedata.normalize("NFD", slug)
    slug = "".join(c for c in slug if unicodedata.category(c) != "Mn")
    slug = _RE_SLUG_STRIP.sub("-", slug).strip("-")
    return slug[:max_len]


def _short_id(url: str) -> str:
    """8-char hash of URL for filename uniqueness."""
    return hashlib.md5(url.encode()).hexdigest()[:8]


class FileStore:
    """Save / load article JSON files to the local filesystem."""

    def __init__(self, base_path: Optional[str] = None) -> None:
        self._base = Path(base_path or settings.FILE_STORAGE_PATH)

    def _article_path(self, url: str, title: str, published_at: Optional[datetime]) -> Path:
        dt = published_at or datetime.utcnow()
        day_dir = self._base / f"{dt.year:04d}" / f"{dt.month:02d}" / f"{dt.day:02d}"
        day_dir.mkdir(parents=True, exist_ok=True)
        slug = _make_slug(title)
        uid = _short_id(url)
        return day_dir / f"{slug}-{uid}.json"

    def save(self, article_data: dict) -> str:
        """
        Persist article dict to a JSON file.

        Args:
            article_data: Dict representation of the article.

        Returns:
            Relative path string (relative to FILE_STORAGE_PATH).
        """
        url = article_data.get("url", "")
        title = article_data.get("title", "untitled")
        published_at_raw = article_data.get("published_at")
        published_at = (
            datetime.fromisoformat(published_at_raw)
            if isinstance(published_at_raw, str)
            else published_at_raw
        )

        file_path = self._article_path(url, title, published_at)

        try:
            with file_path.open("w", encoding="utf-8") as fh:
                json.dump(article_data, fh, ensure_ascii=False, indent=2, default=str)
            rel_path = str(file_path.relative_to(self._base))
            logger.debug("Saved article to %s", file_path)
            return rel_path
        except OSError as exc:
            logger.error("Failed to save article file %s: %s", file_path, exc)
            raise

    def load(self, rel_path: str) -> Optional[dict]:
        """Load article dict from a relative file path."""
        full_path = self._base / rel_path
        if not full_path.exists():
            return None
        try:
            with full_path.open("r", encoding="utf-8") as fh:
                return json.load(fh)
        except (OSError, json.JSONDecodeError) as exc:
            logger.error("Failed to load article file %s: %s", full_path, exc)
            return None

    def exists(self, url: str, title: str, published_at: Optional[datetime]) -> bool:
        """Check whether an article file already exists on disk."""
        return self._article_path(url, title, published_at).exists()


# Module-level singleton
_file_store: Optional[FileStore] = None


def get_file_store() -> FileStore:
    global _file_store
    if _file_store is None:
        _file_store = FileStore()
    return _file_store
