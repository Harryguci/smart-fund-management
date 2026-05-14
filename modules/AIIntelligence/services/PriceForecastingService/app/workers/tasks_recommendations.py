"""Celery tasks for recommendation generation and schedule polling."""

from __future__ import annotations

import asyncio
from typing import Any, Dict, List, Optional

from celery import shared_task

from app.db.session import async_session_maker
from app.services.recommendation_batch_service import RecommendationBatchService


async def _execute_run_async(
    tenant_id: Optional[str],
    symbols: Optional[List[str]],
    trigger_type: str,
) -> Dict[str, Any]:
    async with async_session_maker() as session:
        service = RecommendationBatchService(session)
        return await service.execute_run(
            tenant_id=tenant_id,
            symbols=symbols,
            trigger_type=trigger_type,
        )


async def _scan_due_async() -> List[Dict[str, Any]]:
    async with async_session_maker() as session:
        service = RecommendationBatchService(session)
        return await service.execute_due_schedules()


@shared_task(name="recommendations.execute_run")
def execute_run_task(
    tenant_id: Optional[str] = None,
    symbols: Optional[List[str]] = None,
    trigger_type: str = "manual",
) -> Dict[str, Any]:
    """Execute a recommendation batch run in the background."""
    return asyncio.run(_execute_run_async(tenant_id=tenant_id, symbols=symbols, trigger_type=trigger_type))


@shared_task(name="recommendations.scan_due_settings")
def scan_due_settings_task() -> List[Dict[str, Any]]:
    """Scan configured settings and trigger any due recommendation runs."""
    return asyncio.run(_scan_due_async())
