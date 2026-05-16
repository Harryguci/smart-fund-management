"""Structured ETL context retrieval for FinancialRAGService."""

from __future__ import annotations

import logging
from typing import Any

from sqlalchemy import text

from app.db.etl_session import get_etl_session_local

logger = logging.getLogger(__name__)


def _safe_preview(text_value: str, limit: int = 240) -> str:
    return text_value[: limit - 3] + "..." if len(text_value) > limit else text_value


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


async def _fetch_latest_narrative_documents(session, fund_id: str, tenant_id: str, limit: int = 3) -> list[dict[str, Any]]:
    sql = text(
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
    result = await session.execute(sql, {"fund_id": fund_id, "tenant_id": tenant_id, "limit": limit})
    return [dict(row) for row in result.mappings().all()]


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


def _build_narrative_document_context(document: dict[str, Any], index: int) -> tuple[str, dict[str, Any]]:
    tags = document.get("tags") or []
    if isinstance(tags, str):
        tags = [tags]

    context = "\n".join(
        [
            "[Structured ETL narrative document]",
            f"Snapshot index: {index}",
            f"Document key: {document.get('document_key')}",
            f"Document type: {document.get('document_type')}",
            f"Title: {document.get('title')}",
            f"Published at: {document.get('published_at')}",
            f"Effective from: {document.get('effective_from')}",
            f"Effective to: {document.get('effective_to')}",
            f"Language: {document.get('language') or 'n/a'}",
            f"Tags: {', '.join(tags) if tags else 'none'}",
            "Body:",
            document.get("body") or "",
        ]
    )

    source_metadata = document.get("source_metadata")
    source_preview = ""
    if isinstance(source_metadata, dict):
        source_preview = source_metadata.get("record_hash") or source_metadata.get("source_entity") or ""

    source = {
        "documentId": document.get("document_key") or f"etl-narrative-{index}",
        "title": document.get("title") or document.get("document_type") or "Narrative document",
        "page": index,
        "snippet": _safe_preview(document.get("body") or ""),
        "score": 1.0 - (index - 1) * 0.05,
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
) -> tuple[list[str], list[dict[str, Any]]]:
    """Fetch structured ETL context for the requested fund."""
    session_factory = get_etl_session_local()
    if session_factory is None:
        return [], []

    context_chunks: list[str] = []
    sources: list[dict[str, Any]] = []

    try:
        async with session_factory() as session:
            fund_snapshots = await _fetch_latest_fund_snapshots(session, fund_id, tenant_id, limit=max_snapshots)
            cohort_snapshots = await _fetch_latest_cohort_snapshots(session, fund_id, tenant_id, limit=max_snapshots)
            narrative_documents = await _fetch_latest_narrative_documents(session, fund_id, tenant_id, limit=max_snapshots)

        for index, snapshot in enumerate(fund_snapshots, start=1):
            chunk, source = _build_fund_snapshot_context(snapshot, index)
            context_chunks.append(chunk)
            sources.append(source)

        for index, snapshot in enumerate(cohort_snapshots, start=1):
            chunk, source = _build_cohort_snapshot_context(snapshot, index)
            context_chunks.append(chunk)
            sources.append(source)

        for index, document in enumerate(narrative_documents, start=1):
            chunk, source = _build_narrative_document_context(document, index)
            context_chunks.append(chunk)
            sources.append(source)

        logger.info(
            "Loaded structured ETL context fund=%s tenant=%s fund_snapshots=%d cohort_snapshots=%d narrative_documents=%d",
            fund_id,
            tenant_id,
            len(fund_snapshots),
            len(cohort_snapshots),
            len(narrative_documents),
        )
    except Exception as exc:
        logger.warning("Failed to load structured ETL context: %s", exc, exc_info=True)

    return context_chunks, sources
