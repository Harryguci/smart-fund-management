#!/usr/bin/env python3
"""
Evaluate RAG retrieval quality against tests/fixtures/rag_eval/questions.json.

Usage (from FinancialRAGService directory):
  poetry run python scratch/eval_rag.py --fund-id <fund> --tenant-id <tenant>
"""

from __future__ import annotations

import argparse
import asyncio
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.db.session import get_async_session_local
from app.services.embedding_service import embed_text
from app.services.retrieval_utils import cosine_distance_to_similarity, filter_and_dedupe_chunks


def _load_cases() -> list[dict]:
    fixture = Path(__file__).resolve().parents[1] / "tests" / "fixtures" / "rag_eval" / "questions.json"
    return json.loads(fixture.read_text(encoding="utf-8"))


def _keyword_hit(chunk_text: str, keywords: list[str]) -> bool:
    lowered = chunk_text.lower()
    return any(kw.lower() in lowered for kw in keywords)


async def _eval_retrieval(
    *,
    fund_id: str,
    tenant_id: str,
    retrieve_k: int,
    top_k: int,
) -> dict:
    session_factory = get_async_session_local()
    if session_factory is None:
        raise RuntimeError("DATABASE_URL is not configured")

    cases = _load_cases()
    results: list[dict] = []
    recall_hits = 0

    async with session_factory() as session:
        repo = ChunkRepository(session)
        for case in cases:
            question = case["question"]
            keywords = case.get("expected_keywords") or []
            embedding = await embed_text(question)
            if not embedding:
                results.append({"id": case["id"], "error": "embedding_failed"})
                continue

            raw = await repo.search_similar(
                fund_id=fund_id,
                tenant_id=tenant_id,
                query_embedding=embedding,
                top_k=retrieve_k,
            )
            filtered = filter_and_dedupe_chunks(
                raw,
                max_distance=settings.RAG_MAX_DISTANCE,
                top_k=top_k,
                max_per_document=settings.RAG_MAX_CHUNKS_PER_DOCUMENT,
            )

            hit = False
            top_chunks = []
            for rank, (chunk, doc, dist) in enumerate(filtered, start=1):
                sim = cosine_distance_to_similarity(dist)
                top_chunks.append(
                    {
                        "rank": rank,
                        "chunk_id": chunk.id,
                        "document_id": doc.id,
                        "title": doc.title,
                        "page": chunk.page,
                        "distance": round(float(dist), 4),
                        "similarity": sim,
                        "preview": chunk.content[:200],
                    }
                )
                if not hit and _keyword_hit(chunk.content, keywords):
                    hit = True

            if hit:
                recall_hits += 1

            results.append(
                {
                    "id": case["id"],
                    "question": question,
                    "recall_at_k": hit,
                    "retrieved": len(filtered),
                    "candidates": len(raw),
                    "top_chunks": top_chunks,
                }
            )

    recall_at_k = recall_hits / len(cases) if cases else 0.0
    return {
        "fund_id": fund_id,
        "tenant_id": tenant_id,
        "retrieve_k": retrieve_k,
        "top_k": top_k,
        "recall_at_k": round(recall_at_k, 4),
        "cases": results,
    }


def main() -> None:
    parser = argparse.ArgumentParser(description="Evaluate RAG retrieval recall@k")
    parser.add_argument("--fund-id", required=True)
    parser.add_argument("--tenant-id", default="default")
    parser.add_argument("--retrieve-k", type=int, default=None)
    parser.add_argument("--top-k", type=int, default=None)
    args = parser.parse_args()

    retrieve_k = args.retrieve_k or settings.RAG_RETRIEVE_K
    top_k = args.top_k or settings.RAG_TOP_K

    report = asyncio.run(
        _eval_retrieval(
            fund_id=args.fund_id,
            tenant_id=args.tenant_id,
            retrieve_k=retrieve_k,
            top_k=top_k,
        )
    )
    print(json.dumps(report, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
