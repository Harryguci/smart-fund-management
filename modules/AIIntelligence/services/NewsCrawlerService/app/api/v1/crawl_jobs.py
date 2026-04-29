"""Crawl job management endpoints."""

from __future__ import annotations

import asyncio
import logging
from datetime import datetime
from typing import List, Optional

from fastapi import APIRouter, BackgroundTasks, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.repositories import CrawlJobRepository
from app.db.session import get_db_session
from app.schemas.crawl_job import (
    CrawlJobResponse,
    CrawlStatusResponse,
    TriggerCrawlRequest,
)
from app.workers.scheduler import crawl_and_persist, get_scheduler

logger = logging.getLogger(__name__)

router = APIRouter(prefix="/crawl-jobs", tags=["crawl-jobs"])


def _get_repo(session: AsyncSession = Depends(get_db_session)) -> CrawlJobRepository:
    return CrawlJobRepository(session)


@router.get("", response_model=List[CrawlJobResponse], summary="List recent crawl jobs")
async def list_jobs(
    limit: int = 20,
    offset: int = 0,
    repo: CrawlJobRepository = Depends(_get_repo),
):
    """Return the most recent crawl job records."""
    jobs = await repo.list_jobs(limit=limit, offset=offset)
    return [CrawlJobResponse.model_validate(j) for j in jobs]


@router.post("", response_model=dict, status_code=202, summary="Trigger a manual crawl")
async def trigger_crawl(
    request: TriggerCrawlRequest,
    background_tasks: BackgroundTasks,
):
    """
    Trigger an immediate crawl cycle in the background.

    Returns 202 Accepted immediately; the crawl runs asynchronously.
    """
    logger.info("Manual crawl triggered via API")

    async def _run():
        await crawl_and_persist(trigger="manual")

    background_tasks.add_task(_run)
    return {"message": "Crawl job accepted", "trigger": "manual"}


@router.get("/status", response_model=CrawlStatusResponse, summary="Get scheduler status")
async def get_status(
    repo: CrawlJobRepository = Depends(_get_repo),
):
    """Return current scheduler status and the last crawl job record."""
    scheduler = get_scheduler()
    running = scheduler.running if scheduler else False

    next_run: Optional[datetime] = None
    if running:
        job = scheduler.get_job("cafef_crawl")
        if job and job.next_run_time:
            next_run = job.next_run_time.replace(tzinfo=None)

    last_job = await repo.get_latest()

    return CrawlStatusResponse(
        scheduler_running=running,
        next_run=next_run,
        last_job=CrawlJobResponse.model_validate(last_job) if last_job else None,
    )
