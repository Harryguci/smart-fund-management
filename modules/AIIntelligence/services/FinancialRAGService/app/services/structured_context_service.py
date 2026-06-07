"""Structured ETL context retrieval for FinancialRAGService."""

from __future__ import annotations

import json
import logging
import math
from typing import Any

from sqlalchemy import text
from sqlalchemy.exc import ProgrammingError

from app.core.config import settings
from app.db.etl_session import get_etl_session_local
from app.services.embedding_service import embed_text, embed_texts

logger = logging.getLogger(__name__)


def _safe_preview(text_value: str, limit: int = 240) -> str:
    return text_value[: limit - 3] + "..." if len(text_value) > limit else text_value


def _format_json_preview(value: Any, limit: int = 600) -> str | None:
    if value is None:
        return None
    try:
        text_value = json.dumps(value, ensure_ascii=False, sort_keys=True, default=str)
    except TypeError:
        text_value = str(value)
    if not text_value:
        return None
    return _safe_preview(text_value, limit)


def _format_currency(value: float | None) -> str:
    if value is None:
        return "n/a"
    return f"{value:,.2f}"


def _format_percent(value: float | None) -> str:
    if value is None:
        return "n/a"
    return f"{value:.2f}%"


def _derive_profit_loss_indicator(snapshot: dict[str, Any]) -> float | None:
    unrealized = snapshot.get("unrealized_pnl")
    if unrealized is not None:
        return float(unrealized)

    aum = snapshot.get("aum")
    daily_return = snapshot.get("daily_return")
    if aum is None or daily_return is None:
        return None

    return float(aum) * float(daily_return)


def _cosine_similarity(a: list[float], b: list[float]) -> float:
    if not a or not b or len(a) != len(b):
        return 0.0
    dot = sum(x * y for x, y in zip(a, b, strict=True))
    na = math.sqrt(sum(x * x for x in a))
    nb = math.sqrt(sum(y * y for y in b))
    if na == 0.0 or nb == 0.0:
        return 0.0
    return dot / (na * nb)


async def _fetch_latest_fund_snapshots(session, fund_id: str, tenant_id: str, limit: int = 3) -> list[dict[str, Any]]:
    sql = text(
        """
        select
            fund_id,
            snapshot_date,
            nav,
            aum,
            daily_return,
            week_to_date_return,
            month_to_date_return,
            net_fund_flow,
            subscription_amount,
            redemption_amount,
            cash_ratio,
            unrealized_pnl,
            realized_pnl,
            risk_flags,
            source_metadata
        from ai.fund_snapshots
        where fund_id = :fund_id
          and tenant_id = :tenant_id
        order by snapshot_date desc
        limit :limit
        """
    )
    result = await session.execute(sql, {"fund_id": fund_id, "tenant_id": tenant_id, "limit": limit})
    return [dict(row) for row in result.mappings().all()]


async def _fetch_latest_cohort_snapshots(session, fund_id: str, tenant_id: str, limit: int = 3) -> list[dict[str, Any]]:
    sql = text(
        """
        select
            fund_id,
            cohort_id,
            cohort_name,
            snapshot_date,
            investor_count,
            active_investor_count,
            new_investor_count,
            retained_investor_count,
            average_ticket_size,
            net_fund_flow,
            subscription_count,
            redemption_count,
            compliance_summary_json,
            source_metadata
        from ai.investor_cohort_snapshots
        where fund_id = :fund_id
          and tenant_id = :tenant_id
        order by snapshot_date desc
        limit :limit
        """
    )
    result = await session.execute(sql, {"fund_id": fund_id, "tenant_id": tenant_id, "limit": limit})
    return [dict(row) for row in result.mappings().all()]


async def _fetch_narrative_documents(session, fund_id: str, tenant_id: str, limit: int = 3) -> list[dict[str, Any]]:
    sql_with_summary = text(
        """
        select
            document_key,
            document_type,
            title,
            coalesce(summary_text, '') as summary_text,
            body,
            language,
            tags,
            published_at,
            effective_from,
            effective_to,
            source_metadata
        from ai.narrative_documents
        where fund_id = :fund_id
          and tenant_id = :tenant_id
        order by published_at desc nulls last, processed_at desc
        limit :limit
        """
    )
    try:
        result = await session.execute(
            sql_with_summary, {"fund_id": fund_id, "tenant_id": tenant_id, "limit": limit}
        )
        return [dict(row) for row in result.mappings().all()]
    except ProgrammingError:
        sql_legacy = text(
            """
            select
                document_key,
                document_type,
                title,
                body,
                language,
                tags,
                published_at,
                effective_from,
                effective_to,
                source_metadata
            from ai.narrative_documents
            where fund_id = :fund_id
              and tenant_id = :tenant_id
            order by published_at desc nulls last, processed_at desc
            limit :limit
            """
        )
        result = await session.execute(sql_legacy, {"fund_id": fund_id, "tenant_id": tenant_id, "limit": limit})
        rows = [dict(row) for row in result.mappings().all()]
        for row in rows:
            row.setdefault("summary_text", "")
        return rows


async def _rank_narrative_documents(
    question: str,
    rows: list[dict[str, Any]],
    *,
    top_k: int,
) -> list[tuple[dict[str, Any], float]]:
    """Return top_k narrative rows scored by cosine similarity to the question embedding."""
    if not rows or not question.strip():
        return [(r, 1.0 - i * 0.01) for i, r in enumerate(rows[:top_k])]

    qvec = await embed_text(question)
    if not qvec:
        return [(r, 1.0 - i * 0.01) for i, r in enumerate(rows[:top_k])]

    texts: list[str] = []
    for r in rows:
        summary = (r.get("summary_text") or "").strip()
        body = (r.get("body") or "").strip()
        title = (r.get("title") or "").strip()
        if len(summary) >= 40:
            texts.append(summary[:8000])
        elif body:
            texts.append(body[:2000])
        else:
            texts.append(title[:2000])

    vecs = await embed_texts(texts)
    scored: list[tuple[dict[str, Any], float]] = []
    for row, vec in zip(rows, vecs):
        scored.append((row, _cosine_similarity(qvec, vec)))
    scored.sort(key=lambda x: x[1], reverse=True)
    return scored[:top_k]


def _build_fund_snapshot_context(snapshot: dict[str, Any], index: int) -> tuple[str, dict[str, Any]]:
    risk_flags = snapshot.get("risk_flags") or []
    if isinstance(risk_flags, str):
        risk_flags = [risk_flags]
    unrealized_pnl = float(snapshot.get("unrealized_pnl")) if snapshot.get("unrealized_pnl") is not None else None
    realized_pnl = float(snapshot.get("realized_pnl")) if snapshot.get("realized_pnl") is not None else None
    derived_profit_loss = _derive_profit_loss_indicator(snapshot)

    context = "\n".join(
        [
            "[Structured ETL snapshot - fund]",
            f"Snapshot index: {index}",
            f"Fund ID: {snapshot.get('fund_id')}",
            f"Snapshot date: {snapshot.get('snapshot_date')}",
            f"NAV: {_format_currency(float(snapshot.get('nav')) if snapshot.get('nav') is not None else None)}",
            f"AUM: {_format_currency(float(snapshot.get('aum')) if snapshot.get('aum') is not None else None)}",
            f"Daily return: {_format_percent(float(snapshot.get('daily_return')) * 100 if snapshot.get('daily_return') is not None else None)}",
            f"Week-to-date return: {_format_percent(float(snapshot.get('week_to_date_return')) * 100 if snapshot.get('week_to_date_return') is not None else None)}",
            f"Month-to-date return: {_format_percent(float(snapshot.get('month_to_date_return')) * 100 if snapshot.get('month_to_date_return') is not None else None)}",
            f"Net fund flow: {_format_currency(float(snapshot.get('net_fund_flow')) if snapshot.get('net_fund_flow') is not None else None)}",
            f"Subscriptions: {_format_currency(float(snapshot.get('subscription_amount')) if snapshot.get('subscription_amount') is not None else None)}",
            f"Redemptions: {_format_currency(float(snapshot.get('redemption_amount')) if snapshot.get('redemption_amount') is not None else None)}",
            f"Cash ratio: {_format_percent(float(snapshot.get('cash_ratio')) if snapshot.get('cash_ratio') is not None else None)}",
            f"Unrealized profit/loss: {_format_currency(unrealized_pnl)}",
            f"Realized profit/loss: {_format_currency(realized_pnl)}",
            f"Estimated current profit/loss indicator: {_format_currency(derived_profit_loss)}",
            f"Risk flags: {', '.join(risk_flags) if risk_flags else 'none'}",
            f"Source metadata: {_format_json_preview(source_metadata) or 'n/a'}",
            "If realized/unrealized P/L is n/a, use the estimated current profit/loss indicator as a daily performance proxy only.",
        ]
    )

    source_metadata = snapshot.get("source_metadata")
    source_preview = ""
    if isinstance(source_metadata, dict):
        source_preview = source_metadata.get("record_hash") or source_metadata.get("source_entity") or ""

    source = {
        "documentId": f"etl-fund-{snapshot.get('fund_id')}-{snapshot.get('snapshot_date')}-{index}",
        "title": f"Fund snapshot {snapshot.get('fund_id')} {snapshot.get('snapshot_date')}",
        "page": index,
        "snippet": _safe_preview(
            f"NAV={snapshot.get('nav')} AUM={snapshot.get('aum')} UnrealizedPnL={snapshot.get('unrealized_pnl')} RealizedPnL={snapshot.get('realized_pnl')} NetFlow={snapshot.get('net_fund_flow')} Risks={risk_flags}"
        ),
        "score": 1.0 - (index - 1) * 0.05,
        "chunkId": None,
        "sourceType": "structured",
        "url": None,
        "displayUrl": source_preview or None,
        "publishedAt": str(snapshot.get("snapshot_date")) if snapshot.get("snapshot_date") is not None else None,
    }
    return context, source


def _quality_notes_from_metadata(meta: Any) -> list[str]:
    if not isinstance(meta, dict):
        return []
    raw = meta.get("dataQualityNotes") or meta.get("DataQualityNotes")
    if isinstance(raw, list):
        return [str(x) for x in raw]
    return []


def _build_narrative_document_context(
    document: dict[str, Any],
    index: int,
    *,
    semantic_score: float | None = None,
) -> tuple[str, dict[str, Any]]:
    tags = document.get("tags") or []
    if isinstance(tags, str):
        tags = [tags]
    summary = (document.get("summary_text") or "").strip()
    meta = document.get("source_metadata")
    qnotes = _quality_notes_from_metadata(meta)
    qline = f"Data quality notes: {', '.join(qnotes)}" if qnotes else ""

    lines = [
        "[Structured ETL narrative document]",
        f"Snapshot index: {index}",
        f"Document key: {document.get('document_key')}",
        f"Document type: {document.get('document_type')}",
        f"Title: {document.get('title')}",
    ]
    if summary:
        lines.append(f"Summary: {summary}")
    if qline:
        lines.append(qline)
    lines.extend(
        [
            f"Published at: {document.get('published_at')}",
            f"Effective from: {document.get('effective_from')}",
            f"Effective to: {document.get('effective_to')}",
            f"Language: {document.get('language') or 'n/a'}",
            f"Tags: {', '.join(tags) if tags else 'none'}",
            "Body:",
            document.get("body") or "",
        ]
    )
    context = "\n".join(lines)

    source_metadata = document.get("source_metadata")
    source_preview = ""
    if isinstance(source_metadata, dict):
        source_preview = source_metadata.get("record_hash") or source_metadata.get("source_entity") or ""

    src_score = semantic_score if semantic_score is not None else 1.0 - (index - 1) * 0.05
    source = {
        "documentId": document.get("document_key") or f"etl-narrative-{index}",
        "title": document.get("title") or document.get("document_type") or "Narrative document",
        "page": index,
        "snippet": _safe_preview(summary or (document.get("body") or "")),
        "score": round(float(src_score), 4),
        "chunkId": None,
        "sourceType": "narrative",
        "url": None,
        "displayUrl": source_preview or None,
        "publishedAt": str(document.get("published_at")) if document.get("published_at") is not None else None,
    }
    return context, source


def _build_cohort_snapshot_context(snapshot: dict[str, Any], index: int) -> tuple[str, dict[str, Any]]:
    context = "\n".join(
        [
            "[Structured ETL snapshot - investor cohort]",
            f"Snapshot index: {index}",
            f"Fund ID: {snapshot.get('fund_id')}",
            f"Cohort ID: {snapshot.get('cohort_id')}",
            f"Cohort name: {snapshot.get('cohort_name')}",
            f"Snapshot date: {snapshot.get('snapshot_date')}",
            f"Investor count: {snapshot.get('investor_count')}",
            f"Active investor count: {snapshot.get('active_investor_count')}",
            f"New investor count: {snapshot.get('new_investor_count')}",
            f"Retained investor count: {snapshot.get('retained_investor_count')}",
            f"Average ticket size: {_format_currency(float(snapshot.get('average_ticket_size')) if snapshot.get('average_ticket_size') is not None else None)}",
            f"Net fund flow: {_format_currency(float(snapshot.get('net_fund_flow')) if snapshot.get('net_fund_flow') is not None else None)}",
            f"Subscription count: {snapshot.get('subscription_count')}",
            f"Redemption count: {snapshot.get('redemption_count')}",
            f"Compliance summary: {_format_json_preview(snapshot.get('compliance_summary_json')) or 'n/a'}",
            f"Source metadata: {_format_json_preview(snapshot.get('source_metadata')) or 'n/a'}",
        ]
    )

    source = {
        "documentId": f"etl-cohort-{snapshot.get('fund_id')}-{snapshot.get('cohort_id')}-{snapshot.get('snapshot_date')}-{index}",
        "title": f"Investor cohort {snapshot.get('cohort_name')} {snapshot.get('snapshot_date')}",
        "page": index,
        "snippet": _safe_preview(
            f"Investors={snapshot.get('investor_count')} Active={snapshot.get('active_investor_count')} NetFlow={snapshot.get('net_fund_flow')}"
        ),
        "score": 1.0 - (index - 1) * 0.05,
        "chunkId": None,
        "sourceType": "structured",
        "url": None,
        "displayUrl": None,
        "publishedAt": str(snapshot.get("snapshot_date")) if snapshot.get("snapshot_date") is not None else None,
    }
    return context, source


async def build_structured_context(
    *,
    fund_id: str,
    tenant_id: str,
    max_snapshots: int = 3,
    question: str | None = None,
) -> tuple[list[str], list[dict[str, Any]]]:
    """Fetch structured ETL context for the requested fund.

    When ``question`` is provided and ``ETL_NARRATIVE_SEMANTIC_ENABLED`` is true, narrative documents
    are ranked by embedding similarity instead of recency alone.
    """
    session_factory = get_etl_session_local()
    if session_factory is None:
        return [], []

    context_chunks: list[str] = []
    sources: list[dict[str, Any]] = []

    try:
        async with session_factory() as session:
            fund_snapshots = await _fetch_latest_fund_snapshots(session, fund_id, tenant_id, limit=max_snapshots)
            cohort_snapshots = await _fetch_latest_cohort_snapshots(session, fund_id, tenant_id, limit=max_snapshots)

            use_semantic = bool(
                question
                and question.strip()
                and settings.ETL_NARRATIVE_SEMANTIC_ENABLED
                and settings.ETL_DATABASE_URL
            )
            narrative_fetch_limit = (
                settings.ETL_NARRATIVE_FETCH_LIMIT if use_semantic else max_snapshots
            )
            narrative_raw = await _fetch_narrative_documents(
                session, fund_id, tenant_id, limit=narrative_fetch_limit
            )
            if use_semantic:
                ranked = await _rank_narrative_documents(
                    question or "",
                    narrative_raw,
                    top_k=settings.ETL_NARRATIVE_SEMANTIC_TOP_K,
                )
                narrative_documents_scored = ranked
            else:
                narrative_documents_scored = [(r, 1.0 - i * 0.01) for i, r in enumerate(narrative_raw[:max_snapshots])]

        for index, snapshot in enumerate(fund_snapshots, start=1):
            chunk, source = _build_fund_snapshot_context(snapshot, index)
            context_chunks.append(chunk)
            sources.append(source)

        for index, snapshot in enumerate(cohort_snapshots, start=1):
            chunk, source = _build_cohort_snapshot_context(snapshot, index)
            context_chunks.append(chunk)
            sources.append(source)

        for index, (document, sem_score) in enumerate(narrative_documents_scored, start=1):
            chunk, source = _build_narrative_document_context(
                document, index, semantic_score=sem_score if use_semantic else None
            )
            context_chunks.append(chunk)
            sources.append(source)

        logger.info(
            "Loaded structured ETL context fund=%s tenant=%s fund_snapshots=%d cohort_snapshots=%d "
            "narrative_documents=%d semantic=%s",
            fund_id,
            tenant_id,
            len(fund_snapshots),
            len(cohort_snapshots),
            len(narrative_documents_scored),
            use_semantic,
        )
    except Exception as exc:
        logger.warning("Failed to load structured ETL context: %s", exc, exc_info=True)

    return context_chunks, sources
