"""Repository for AnalysisJob records."""

from __future__ import annotations

from typing import Optional

from sqlalchemy import Select, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.models.analysis_job import AnalysisJob


class AnalysisJobRepository:
    """Data access layer for analysis jobs."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def create_job(self, job_type: str, payload: Optional[dict] = None) -> AnalysisJob:
        job = AnalysisJob(job_type=job_type, status="queued", payload=payload or {})
        self._session.add(job)
        await self._session.commit()
        await self._session.refresh(job)
        return job

    async def get_job(self, job_id) -> Optional[AnalysisJob]:
        stmt: Select = select(AnalysisJob).where(AnalysisJob.id == job_id)
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none()

