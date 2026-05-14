"""Hybrid RAG query service.

The service prefers indexed fund documents, but can also augment answers with
fresh web search results when explicitly requested.
"""

from __future__ import annotations

import logging
from typing import Any

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.services.embedding_service import embed_text
from app.services.llm_service import generate_answer
from app.services.structured_context_service import build_structured_context
from app.services.web_search_service import get_web_search_client

logger = logging.getLogger(__name__)


def _safe_preview(text: str, limit: int = 200) -> str:
    return text[: limit - 3] + "..." if len(text) > limit else text


def _build_local_context(
    results: list[tuple[Any, Any, float]],
) -> tuple[list[str], list[dict[str, Any]]]:
    context_chunks: list[str] = []
    sources: list[dict[str, Any]] = []

    for chunk, doc, score in results:
        snippet = _safe_preview(chunk.content)
        context_chunks.append(
            "\n".join(
                [
                    "[Local fund document]",
                    f"Title: {doc.title}",
                    f"Document ID: {doc.id}",
                    f"Page: {chunk.page}",
                    f"Similarity: {round(float(score), 4)}",
                    "Content:",
                    chunk.content,
                ]
            )
        )
        sources.append(
            {
                "documentId": doc.id,
                "title": doc.title,
                "page": chunk.page,
                "snippet": snippet,
                "score": round(float(score), 4),
                "chunkId": chunk.id,
                "sourceType": "document",
                "url": None,
                "displayUrl": None,
                "publishedAt": None,
            }
        )

    return context_chunks, sources


def _build_web_query(
    question: str,
    *,
    fund_id: str,
    query_context: dict[str, Any] | None,
    web_search_query: str | None,
) -> str:
    """Build a search query that biases Google toward the relevant fund."""
    if web_search_query and web_search_query.strip():
        return web_search_query.strip()

    parts = [question.strip()]
    if fund_id:
        parts.append(fund_id)

    if isinstance(query_context, dict):
        fund_name = query_context.get("fundName") or query_context.get("portfolioName")
        if isinstance(fund_name, str) and fund_name.strip():
            parts.append(fund_name.strip())

        portfolio_id = query_context.get("portfolioId")
        if isinstance(portfolio_id, str) and portfolio_id.strip():
            parts.append(portfolio_id.strip())

        symbols = query_context.get("symbols")
        if isinstance(symbols, list):
            parts.extend(str(symbol).strip() for symbol in symbols[:5] if str(symbol).strip())

        view = query_context.get("view")
        if isinstance(view, str) and view.strip():
            parts.append(view.strip())

    deduped: list[str] = []
    seen: set[str] = set()
    for part in parts:
        normalized = " ".join(part.split())
        if normalized and normalized.lower() not in seen:
            seen.add(normalized.lower())
            deduped.append(normalized)
    return " ".join(deduped)


def _build_web_context(
    results: list[Any],
) -> tuple[list[str], list[dict[str, Any]]]:
    context_chunks: list[str] = []
    sources: list[dict[str, Any]] = []

    for index, result in enumerate(results, start=1):
        context_chunks.append(
            "\n".join(
                [
                    "[Web search result]",
                    f"Rank: {index}",
                    f"Title: {result.title}",
                    f"URL: {result.link}",
                    f"Display URL: {result.display_link or result.link}",
                    f"Published: {result.published_at or 'unknown'}",
                    "Snippet:",
                    result.snippet,
                ]
            )
        )
        sources.append(
            {
                "documentId": f"web-{index}",
                "title": result.title,
                "page": index,
                "snippet": _safe_preview(result.snippet),
                "score": round(max(0.0, 1.0 - (index - 1) * 0.05), 4),
                "chunkId": None,
                "sourceType": "web",
                "url": result.link,
                "displayUrl": result.display_link or result.link,
                "publishedAt": result.published_at,
            }
        )

    return context_chunks, sources


def _confidence_score(local_count: int, web_count: int) -> float:
    score = 0.25
    score += min(0.45, 0.11 * local_count)
    score += min(0.20, 0.05 * web_count)
    if local_count and web_count:
        score += 0.05
    return min(0.95, score)


async def query_fund(
    *,
    fund_id: str,
    tenant_id: str,
    question: str,
    session,
    language: str = "en",
    query_context: dict[str, Any] | None = None,
    use_web_search: bool = False,
    web_search_query: str | None = None,
    web_search_freshness: str | None = None,
    web_search_max_results: int | None = None,
    fund_facts_text: str | None = None,
    client_context_text: str | None = None,
) -> tuple[str, float, list[dict[str, Any]]]:
    """
    Run hybrid RAG: retrieve local chunks, optionally add fresh web search results,
    then generate an answer with the configured LLM.
    """
    try:
        has_live_context = bool(
            (fund_facts_text and fund_facts_text.strip())
            or (client_context_text and client_context_text.strip())
        )

        query_embedding = await embed_text(question)
        if not query_embedding:
            return (
                "Failed to embed the question. Embedding service may be unavailable.",
                0.0,
                [],
            )

        chunk_repo = ChunkRepository(session)
        results = await chunk_repo.search_similar(
            fund_id=fund_id,
            tenant_id=tenant_id,
            query_embedding=query_embedding,
            top_k=settings.RAG_TOP_K,
        )

        local_context_chunks, local_sources = _build_local_context(results)
        all_context_chunks = list(local_context_chunks)
        all_sources = list(local_sources)
        structured_context_chunks: list[str] = []
        structured_sources: list[dict[str, Any]] = []
        if settings.ETL_DATABASE_URL:
            structured_context_chunks, structured_sources = await build_structured_context(
                fund_id=fund_id,
                tenant_id=tenant_id,
                max_snapshots=3,
            )
            all_context_chunks = structured_context_chunks + all_context_chunks
            all_sources = structured_sources + all_sources
        web_sources: list[dict[str, Any]] = []

        should_search_web = use_web_search or bool(
            settings.WEB_SEARCH_AUTO_FALLBACK and not local_context_chunks
        )

        if should_search_web:
            config_issues = settings.validate_web_search_provider_config(enabled=True)
            if config_issues:
                logger.warning(
                    "Web search requested but not configured: %s",
                    ", ".join(config_issues),
                )
                if not all_context_chunks and not has_live_context:
                    return (
                        "Web search is enabled but not configured. Set WEB_SEARCH_PROVIDER to 'duckduckgo' or configure the selected provider credentials.",
                        0.0,
                        [],
                    )
            else:
                search_client = get_web_search_client()
                search_query = _build_web_query(
                    question,
                    fund_id=fund_id,
                    query_context=query_context,
                    web_search_query=web_search_query,
                )
                try:
                    if search_client is None:
                        logger.info("Web search provider disabled by configuration")
                        if not all_context_chunks and not has_live_context:
                            return (
                                "Web search is disabled. Set WEB_SEARCH_PROVIDER to 'duckduckgo' or 'brave' to enable fresh results.",
                                0.0,
                                [],
                            )
                    else:
                        web_results = await search_client.search(
                            search_query,
                            max_results=web_search_max_results,
                            freshness=web_search_freshness,
                        )
                        web_context_chunks, web_sources = _build_web_context(web_results)
                        all_context_chunks.extend(web_context_chunks)
                        all_sources.extend(web_sources)
                except Exception as exc:
                    logger.warning("Web search query failed: %s", exc, exc_info=True)

        if not all_context_chunks and not has_live_context:
            logger.info(
                "No relevant local or web context and no live fund summary for fund=%s tenant=%s",
                fund_id,
                tenant_id,
            )
            return (
                "I could not find any relevant information in the uploaded documents "
                "or recent web search results for this fund, and no live fund summary was available. "
                "The question may be outside the scope of the available data. "
                "Upload documents or configure fund admin API access for operational metrics.",
                0.0,
                [],
            )

        if not all_context_chunks:
            logger.info(
                "No RAG chunks; answering from live fund / UI context only fund=%s tenant=%s",
                fund_id,
                tenant_id,
            )

        answer = await generate_answer(
            question,
            all_context_chunks,
            language=language,
            fund_facts_text=fund_facts_text,
            client_context_text=client_context_text,
        )
        if not answer:
            answer = "I could not generate an answer based on the available context."

        confidence = _confidence_score(len(local_sources), len(web_sources))
        if structured_context_chunks:
            confidence = min(0.98, confidence + 0.1)
        if has_live_context and not local_context_chunks and not web_sources:
            confidence = min(0.98, confidence + 0.05)

        logger.info(
            "Query answered: fund=%s tenant=%s structured_chunks=%d local_chunks=%d web_sources=%d confidence=%.2f",
            fund_id,
            tenant_id,
            len(structured_context_chunks),
            len(local_sources),
            len(web_sources),
            confidence,
        )

        return answer, confidence, all_sources

    except Exception as e:
        logger.error("RAG query failed: %s", e, exc_info=True)
        if "Connection" in str(type(e).__name__):
            return (
                "AI backend is unreachable. Verify provider credentials/endpoints.",
                0.0,
                [],
            )
        return (
            f"An error occurred while processing your query: {str(e)}",
            0.0,
            [],
        )
