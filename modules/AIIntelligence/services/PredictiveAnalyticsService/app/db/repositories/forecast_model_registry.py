"""Repository for persisting and loading trained deep learning model metadata.

Stores model versions, file paths, training metrics, and inference stats
so the service can track which model version is active and retrieve it
for inference.
"""

import json
import logging
from datetime import datetime
from typing import Any, Dict, List, Optional

from sqlalchemy import select, desc
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import ForecastModelRecord

logger = logging.getLogger(__name__)


class ForecastModelRegistry:
    """Manages persistence of trained DL model metadata."""

    def __init__(self, session: AsyncSession):
        self.session = session

    async def save_model_record(
        self,
        model_version: str,
        model_type: str,  # "transformer-tft", "patchtst", "ensemble"
        checkpoint_path: str,
        symbols_trained: List[str],
        train_metrics: Dict[str, Any],
        val_metrics: Dict[str, Any],
        hyperparams: Dict[str, Any],
        status: str = "completed",
        error_message: Optional[str] = None,
    ) -> "ForecastModelRecord":
        """Save a trained model record to the database."""
        record = ForecastModelRecord(
            model_version=model_version,
            model_type=model_type,
            checkpoint_path=checkpoint_path,
            symbols_trained=symbols_trained,
            train_metrics=train_metrics,
            val_metrics=val_metrics,
            hyperparams=hyperparams,
            status=status,
            error_message=error_message,
            created_at=datetime.utcnow(),
        )
        self.session.add(record)
        await self.session.commit()
        await self.session.refresh(record)
        logger.info(
            "Saved model record: version=%s type=%s id=%d path=%s",
            model_version, model_type, record.id, checkpoint_path,
        )
        return record

    async def get_latest_active_model(
        self, model_type: str = "transformer-tft"
    ) -> Optional["ForecastModelRecord"]:
        """Fetch the most recent completed model of a given type."""
        stmt = (
            select(ForecastModelRecord)
            .where(
                ForecastModelRecord.model_type == model_type,
                ForecastModelRecord.status == "completed",
            )
            .order_by(desc(ForecastModelRecord.created_at))
            .limit(1)
        )
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()

    async def list_models(
        self,
        model_type: Optional[str] = None,
        status: Optional[str] = None,
        limit: int = 20,
    ) -> List["ForecastModelRecord"]:
        """List model records with optional filters."""
        stmt = select(ForecastModelRecord)
        if model_type:
            stmt = stmt.where(ForecastModelRecord.model_type == model_type)
        if status:
            stmt = stmt.where(ForecastModelRecord.status == status)
        stmt = stmt.order_by(desc(ForecastModelRecord.created_at)).limit(limit)
        result = await self.session.execute(stmt)
        return list(result.scalars().all())

    async def get_model_by_version(
        self, model_version: str
    ) -> Optional["ForecastModelRecord"]:
        """Fetch a specific model by version string."""
        stmt = select(ForecastModelRecord).where(
            ForecastModelRecord.model_version == model_version
        )
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()

    async def update_model_status(
        self,
        record_id: int,
        status: str,
        val_metrics: Optional[Dict[str, Any]] = None,
        error_message: Optional[str] = None,
    ) -> Optional["ForecastModelRecord"]:
        """Update model status after training completes or fails."""
        stmt = select(ForecastModelRecord).where(ForecastModelRecord.id == record_id)
        result = await self.session.execute(stmt)
        record = result.scalar_one_or_none()
        if not record:
            logger.warning("Model record %d not found for status update", record_id)
            return None
        record.status = status
        if val_metrics:
            record.val_metrics = val_metrics
        if error_message:
            record.error_message = error_message
        await self.session.commit()
        await self.session.refresh(record)
        return record