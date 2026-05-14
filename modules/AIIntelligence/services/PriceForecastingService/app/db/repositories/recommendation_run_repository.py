"""Repository for recommendation run metadata."""

from datetime import datetime
from typing import Any, Dict, List, Optional

from sqlalchemy import Select, desc, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models.recommendation_run import RecommendationRun
from app.db.repositories._uuid import normalize_uuid


class RecommendationRunRepository:
    """Data access layer for recommendation run execution metadata."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def create_run(
        self,
        tenant_id: Optional[str],
        trigger_type: str,
        symbols: List[str],
        settings_snapshot: Dict[str, Any],
    ) -> RecommendationRun:
        run = RecommendationRun(
            tenant_id=normalize_uuid(tenant_id),
            trigger_type=trigger_type,
            status="running",
            symbols_json=[symbol.upper() for symbol in symbols],
            settings_snapshot_json=settings_snapshot,
            started_at=datetime.utcnow(),
        )
        self._session.add(run)
        await self._session.commit()
        await self._session.refresh(run)
        return run

    async def mark_completed(self, run_id: str, generated_count: int) -> RecommendationRun:
        run = await self.get_run(run_id)
        run.status = "completed"
        run.generated_count = generated_count
        run.completed_at = datetime.utcnow()
        await self._session.commit()
        await self._session.refresh(run)
        return run

    async def mark_failed(self, run_id: str, error_text: str) -> RecommendationRun:
        run = await self.get_run(run_id)
        run.status = "failed"
        run.error_text = error_text
        run.completed_at = datetime.utcnow()
        await self._session.commit()
        await self._session.refresh(run)
        return run

    async def get_run(self, run_id: str) -> Optional[RecommendationRun]:
        stmt: Select = select(RecommendationRun).where(RecommendationRun.id == normalize_uuid(run_id))
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none()

    async def list_runs(
        self, tenant_id: Optional[str] = None, limit: int = 20
    ) -> List[RecommendationRun]:
        stmt: Select = select(RecommendationRun)
        if tenant_id:
            stmt = stmt.where(RecommendationRun.tenant_id == normalize_uuid(tenant_id))
        stmt = stmt.order_by(desc(RecommendationRun.created_at)).limit(limit)
        result = await self._session.execute(stmt)
        return list(result.scalars().all())

    async def has_window_run(
        self,
        tenant_id: Optional[str],
        trigger_type: str,
        window_start_utc: datetime,
    ) -> bool:
        stmt: Select = (
            select(RecommendationRun)
            .where(
                RecommendationRun.tenant_id == normalize_uuid(tenant_id),
                RecommendationRun.trigger_type == trigger_type,
                RecommendationRun.created_at >= window_start_utc,
            )
            .order_by(desc(RecommendationRun.created_at))
            .limit(1)
        )
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none() is not None

    def to_dict(self, run: RecommendationRun) -> Dict[str, Any]:
        return {
            "id": str(run.id),
            "tenant_id": str(run.tenant_id),
            "trigger_type": run.trigger_type,
            "status": run.status,
            "symbols": run.symbols_json or [],
            "generated_count": run.generated_count,
            "error_text": run.error_text,
            "created_at": run.created_at.isoformat() if run.created_at else None,
            "started_at": run.started_at.isoformat() if run.started_at else None,
            "completed_at": run.completed_at.isoformat() if run.completed_at else None,
        }
