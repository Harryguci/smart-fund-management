"""Shared RAG query orchestration for admin and investor endpoints."""

from __future__ import annotations

import asyncio
import logging
import time
from typing import Any, Literal

from app.core.config import settings
from app.db.repositories.query_log_repository import QueryLogRepository
from app.integrations.rabbitmq import publish_rag_query_completed
from app.schemas.rag import RagAnswerResponse, RagQueryRequest, RagSourceItem
from app.services.fund_facts_client import (
    extract_date_from_question,
    fetch_fund_facts_summary_text,
    fetch_fund_nav_history_summary_text,
    format_client_context_dict,
)
from app.services.investor_holdings_context_client import fetch_investor_holdings_context_text
from app.services.instrument_resolver import format_instrument_resolution_context
from app.services.market_context_client import fetch_market_context_texts
from app.services.etl_news_context_client import fetch_etl_news_context_texts
from app.services.news_context_client import fetch_news_context_texts
from app.services.portfolio_context_client import fetch_portfolio_context_text
from app.services.language_utils import resolve_response_language
from app.services.query_routing import effective_document_focus
from app.services.rag_service import query_fund

logger = logging.getLogger(__name__)


def _ai_config_issues() -> list[str]:
    return settings.validate_embedding_provider_config() + settings.validate_llm_provider_config()


def _normalize_source_item(source) -> dict:
    if isinstance(source, dict):
        return source
    if isinstance(source, tuple):
        return {
            "documentId": source[0] if len(source) > 0 else "",
            "title": source[1] if len(source) > 1 else "",
            "page": source[2] if len(source) > 2 else 1,
            "snippet": source[3] if len(source) > 3 else "",
            "score": source[4] if len(source) > 4 else None,
            "chunkId": source[5] if len(source) > 5 else None,
            "sourceType": source[6] if len(source) > 6 else "document",
            "url": source[7] if len(source) > 7 else None,
            "displayUrl": source[8] if len(source) > 8 else None,
            "publishedAt": source[9] if len(source) > 9 else None,
        }
    return {
        "documentId": getattr(source, "documentId", ""),
        "title": getattr(source, "title", ""),
        "page": getattr(source, "page", 1),
        "snippet": getattr(source, "snippet", ""),
        "score": getattr(source, "score", None),
        "chunkId": getattr(source, "chunkId", None),
        "sourceType": getattr(source, "sourceType", "document"),
        "url": getattr(source, "url", None),
        "displayUrl": getattr(source, "displayUrl", None),
        "publishedAt": getattr(source, "publishedAt", None),
    }


def _merge_sources(*source_groups: list[dict[str, Any]]) -> list[dict[str, Any]]:
    merged: list[dict[str, Any]] = []
    seen_keys: set[str] = set()
    for group in source_groups:
        for source in group:
            key = str(
                source.get("url")
                or source.get("displayUrl")
                or source.get("documentId")
                or source.get("title")
            )
            if key in seen_keys:
                continue
            seen_keys.add(key)
            merged.append(source)
    return merged


async def execute_fund_query(
    *,
    fund_id: str,
    body: RagQueryRequest,
    tenant_id: str,
    user_id: str,
    authorization: str | None,
    session_factory,
    audience: Literal["admin", "investor", "guest"] = "admin",
) -> RagAnswerResponse:
    """Build live context, run retrieval + LLM, persist logs, and return the answer."""
    if not settings.DATABASE_URL or session_factory is None:
        return RagAnswerResponse(
            answer="Document storage is not configured. Set DATABASE_URL to enable Q&A.",
            confidence=0.0,
            sources=[],
        )

    ai_issues = _ai_config_issues()
    if ai_issues:
        return RagAnswerResponse(
            answer=(
                "AI services are not configured. "
                f"Resolve: {', '.join(ai_issues)}."
            ),
            confidence=0.0,
            sources=[],
        )

    question_text = body.question or ""
    response_language = resolve_response_language(
        requested=body.language,
        question=question_text,
    )
    question_date = extract_date_from_question(question_text)
    document_focus = effective_document_focus(body.context, question_text)
    extra_context_sections: list[str] = []
    extra_sources: list[dict[str, Any]] = []
    fund_facts_text = None

    instrument_resolution_text = format_instrument_resolution_context(question_text, body.context)
    if instrument_resolution_text:
        extra_context_sections.append(instrument_resolution_text)

    if document_focus:
        if body.context:
            extra_context_sections.append(
                "### Additional context from the application (UI)\n"
                + format_client_context_dict(body.context),
            )
    elif audience == "admin":
        try:
            fund_facts_text = await fetch_fund_facts_summary_text(fund_id, authorization)
        except Exception as exc:
            logger.warning("Failed to fetch live fund facts for %s: %s", fund_id, exc, exc_info=True)

        try:
            portfolio_context_text = await fetch_portfolio_context_text(
                question_text,
                fund_id,
                authorization,
                query_context=body.context,
            )
        except Exception as exc:
            logger.warning("Failed to fetch portfolio context for %s: %s", fund_id, exc, exc_info=True)
            portfolio_context_text = None
        if portfolio_context_text:
            extra_context_sections.append(
                "### Live portfolio profit/loss context from Trading Service\n"
                + portfolio_context_text
            )

        if question_date and "nav" in question_text.lower():
            try:
                nav_history_text = await fetch_fund_nav_history_summary_text(
                    fund_id,
                    authorization,
                    from_date=question_date,
                )
            except Exception as exc:
                logger.warning("Failed to fetch NAV history for %s: %s", fund_id, exc, exc_info=True)
                nav_history_text = None
            if nav_history_text:
                extra_context_sections.append(
                    "### Historical NAV data from Fund Balance\n" + nav_history_text
                )
    elif audience == "investor":
        try:
            holdings_text = await fetch_investor_holdings_context_text(
                fund_id,
                authorization,
                question=question_text,
                query_context=body.context,
            )
        except Exception as exc:
            logger.warning("Failed to fetch investor holdings for %s: %s", fund_id, exc, exc_info=True)
            holdings_text = None
        if holdings_text:
            extra_context_sections.append(
                "### Your certificate holdings and wallet\n" + holdings_text
            )

    if not document_focus:
        try:
            market_contexts = await fetch_market_context_texts(
                question_text,
                authorization,
                query_context=body.context,
            )
        except Exception as exc:
            logger.warning("Failed to fetch market context for %s: %s", fund_id, exc, exc_info=True)
            market_contexts = []
        if market_contexts:
            extra_context_sections.append(
                "### Live market data from Market Data Service\n" + "\n\n".join(market_contexts)
            )

        try:
            has_bearer = bool(
                authorization and authorization.lower().startswith("bearer ")
            )
            if audience == "guest" or not has_bearer:
                news_contexts, news_sources = await fetch_etl_news_context_texts(
                    question_text,
                    query_context=body.context,
                )
            else:
                news_contexts, news_sources = await fetch_news_context_texts(
                    question_text,
                    authorization,
                    query_context=body.context,
                )
        except Exception as exc:
            logger.warning("Failed to fetch news context for %s: %s", fund_id, exc, exc_info=True)
            news_contexts = []
            news_sources = []
        if news_contexts:
            extra_context_sections.append(
                "### Latest system news from NewsCrawlerService\n" + "\n\n".join(news_contexts)
            )
        if news_sources:
            extra_sources.extend(news_sources)

        if body.context:
            extra_context_sections.insert(
                0,
                "### Additional context from the application (UI)\n"
                + format_client_context_dict(body.context),
            )

    client_context_text = "\n\n".join(extra_context_sections) if extra_context_sections else None

    web_search_enabled = (
        False
        if audience in ("investor", "guest") or document_focus
        else bool(body.useWebSearch)
    )
    web_search_query = None
    web_search_freshness = body.webSearchFreshness
    web_search_max_results = body.webSearchMaxResults
    if audience == "admin" and isinstance(body.context, dict):
        web_search_enabled = web_search_enabled or bool(body.context.get("useWebSearch"))
        web_search_query = body.context.get("webSearchQuery")
        web_search_freshness = body.context.get("webSearchFreshness", web_search_freshness)
        web_search_max_results = body.context.get("webSearchMaxResults", web_search_max_results)

    investor_user_id = user_id if audience == "investor" else None
    started = time.perf_counter()

    async with session_factory() as session:
        answer, confidence, sources = await query_fund(
            fund_id=fund_id,
            tenant_id=tenant_id,
            question=question_text,
            session=session,
            language=response_language,
            query_context=body.context,
            use_web_search=web_search_enabled,
            web_search_query=web_search_query,
            web_search_freshness=web_search_freshness,
            web_search_max_results=web_search_max_results,
            fund_facts_text=fund_facts_text,
            client_context_text=client_context_text,
            investor_user_id=investor_user_id,
            document_focus=document_focus,
        )
    merged_sources = _merge_sources(extra_sources, [_normalize_source_item(src) for src in sources])
    latency_ms = (time.perf_counter() - started) * 1000

    response = RagAnswerResponse(
        answer=answer,
        confidence=round(confidence, 2),
        conversationId=body.conversationId,
        latencyMs=round(latency_ms, 2),
        disclaimer="AI-generated answer. Verify with cited sources before acting.",
        sources=[
            RagSourceItem(
                documentId=str(source.get("documentId") or ""),
                title=str(source.get("title") or ""),
                page=int(source.get("page") or 1),
                snippet=str(source.get("snippet") or ""),
                score=source.get("score"),
                chunkId=source.get("chunkId"),
                sourceType=str(source.get("sourceType") or "document"),
                url=source.get("url"),
                displayUrl=source.get("displayUrl"),
                publishedAt=source.get("publishedAt"),
            )
            for source in merged_sources
        ],
    )

    asyncio.create_task(
        publish_rag_query_completed(
            fund_id=fund_id,
            question=question_text,
            confidence=response.confidence,
            source_count=len(response.sources),
            language=response_language,
        )
    )

    try:
        async with session_factory() as log_session:
            log_repo = QueryLogRepository(log_session)
            await log_repo.create(
                fund_id=fund_id,
                tenant_id=tenant_id,
                user_id=user_id,
                conversation_id=body.conversationId,
                question=question_text,
                answer=response.answer,
                confidence=response.confidence,
                latency_ms=response.latencyMs,
                sources=[
                    {
                        "documentId": src.documentId,
                        "title": src.title,
                        "page": src.page,
                        "snippet": src.snippet,
                        "score": src.score,
                        "chunkId": src.chunkId,
                        "sourceType": src.sourceType,
                        "url": src.url,
                        "displayUrl": src.displayUrl,
                        "publishedAt": src.publishedAt,
                    }
                    for src in response.sources
                ],
                language=response_language,
            )
    except Exception as exc:
        logger.warning("Failed to persist RAG query log: %s", exc, exc_info=True)

    return response
