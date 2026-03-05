"""API endpoints for querying background job status."""

from __future__ import annotations

from uuid import UUID

from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.ext.asyncio import AsyncSession

from app.core.security import UserContext, require_finance_admin
from app.db.repositories.analysis_job_repository import AnalysisJobRepository
from app.db.session import get_db


router = APIRouter()


@router.get(
    "/{job_id}",
    summary="Get analysis job status",
    description="Retrieve the status and basic information about a background analysis job.",
)
async def get_job_status(
    job_id: UUID,
    db: AsyncSession = Depends(get_db),
    current_user: UserContext = Depends(require_finance_admin),
):
    repo = AnalysisJobRepository(session=db)
    job = await repo.get_job(job_id)
    if job is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="Job not found",
        )
    return {
        "id": str(job.id),
        "job_type": job.job_type,
        "status": job.status,
        "queued_at": job.queued_at,
        "started_at": job.started_at,
        "completed_at": job.completed_at,
    }

