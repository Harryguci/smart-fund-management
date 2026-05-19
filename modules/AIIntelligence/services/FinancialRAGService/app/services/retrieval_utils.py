"""Retrieval post-processing: distance filter, per-document cap, similarity scores."""

from __future__ import annotations

from typing import Any


def cosine_distance_to_similarity(distance: float) -> float:
    """Convert pgvector cosine distance to similarity (higher is better)."""
    return round(max(0.0, 1.0 - float(distance)), 4)


def filter_and_dedupe_chunks(
    results: list[tuple[Any, Any, float]],
    *,
    max_distance: float,
    top_k: int,
    max_per_document: int,
) -> list[tuple[Any, Any, float]]:
    """
    Filter by max cosine distance, keep best chunks per document, return top_k overall.
    """
    filtered = [(c, d, dist) for c, d, dist in results if float(dist) <= max_distance]
    filtered.sort(key=lambda item: item[2])

    by_document: dict[str, list[tuple[Any, Any, float]]] = {}
    for chunk, doc, dist in filtered:
        doc_id = getattr(doc, "id", None) or str(doc)
        by_document.setdefault(doc_id, []).append((chunk, doc, dist))

    selected: list[tuple[Any, Any, float]] = []
    for items in by_document.values():
        items.sort(key=lambda item: item[2])
        selected.extend(items[:max_per_document])

    selected.sort(key=lambda item: item[2])
    return selected[:top_k]
