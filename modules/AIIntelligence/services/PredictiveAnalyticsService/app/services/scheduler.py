"""Scheduled retraining for DL forecast models.

Uses asyncio-based background task scheduling to automatically retrain
the TFT model on a weekly cadence.
"""

import asyncio
import logging
from datetime import datetime, timezone
from typing import Optional

from sqlalchemy.ext.asyncio import AsyncSession, create_async_engine
from sqlalchemy.orm import sessionmaker

from app.core.config import settings
from app.core.forecast_config import TRAINING as train_cfg
from app.services.train_service import TrainingService
from app.models.tft_model import ModelRegistry

logger = logging.getLogger(__name__)


class ForecastTrainingScheduler:
    """
    Background scheduler for periodic model retraining.

    Usage:
        scheduler = ForecastTrainingScheduler()
        await scheduler.start()  # starts the background loop
        await scheduler.stop()   # stops gracefully
    """

    def __init__(self):
        self._task: Optional[asyncio.Task] = None
        self._running = False
        self._interval_seconds = train_cfg.retrain_freq_days * 86400  # days to seconds
        self._engine = None
        self._session_factory = None

    async def start(self):
        """Start the scheduler background loop."""
        if self._running:
            logger.warning("Scheduler is already running")
            return

        self._running = True
        self._task = asyncio.create_task(self._scheduler_loop())
        logger.info(
            "Forecast training scheduler started (interval=%d days, %d seconds)",
            train_cfg.retrain_freq_days, self._interval_seconds,
        )

    async def stop(self):
        """Stop the scheduler gracefully."""
        self._running = False
        if self._task:
            self._task.cancel()
            try:
                await self._task
            except asyncio.CancelledError:
                pass
            self._task = None
        logger.info("Forecast training scheduler stopped")

    @property
    def is_running(self) -> bool:
        return self._running

    async def _get_db_session(self) -> AsyncSession:
        """Create a new DB session for the background task."""
        if self._engine is None:
            self._engine = create_async_engine(
                settings.FEATURE_STORE_DATABASE_URL,
                pool_size=2,
                max_overflow=4,
            )
            self._session_factory = sessionmaker(
                self._engine,
                class_=AsyncSession,
                expire_on_commit=False,
            )
        return self._session_factory()

    async def _scheduler_loop(self):
        """Main scheduler loop: wait → train → wait → train ..."""
        while self._running:
            try:
                logger.info("Scheduler: checking if retraining is needed...")
                await self._execute_retraining_if_needed()
            except Exception as e:
                logger.error("Scheduler iteration failed: %s", e, exc_info=True)

            # Wait for the next interval
            for _ in range(self._interval_seconds):
                if not self._running:
                    break
                await asyncio.sleep(1)

    async def _execute_retraining_if_needed(self):
        """
        Check if retraining is needed and execute if so.
        Currently retrains on schedule regardless (simple approach).
        Future: check model age, data drift, etc.
        """
        db_session = await self._get_db_session()
        try:
            training_service = TrainingService(db_session=db_session)

            # Skip if already training
            if training_service.is_training:
                logger.info("Scheduler: training already in progress, skipping")
                return

            # Check if we have a model already loaded
            loaded_versions = ModelRegistry.list_versions()
            if loaded_versions:
                logger.info(
                    "Scheduler: model %s already loaded, skipping retraining",
                    loaded_versions[-1],
                )
                # For now, skip if a model is already loaded.
                # In production, implement model age checking and drift detection.
                return

            # Run training
            logger.info("Scheduler: starting scheduled retraining...")
            result = await training_service.run_training()

            status = result.get("status", "unknown")
            if status == "completed":
                logger.info(
                    "Scheduler: retraining completed successfully: version=%s, "
                    "MAE=%.4f, duration=%.1fs",
                    result.get("model_version"),
                    result.get("val_metrics", {}).get("mae", float("nan")),
                    result.get("training_duration_seconds", 0),
                )
            else:
                logger.warning(
                    "Scheduler: retraining finished with status=%s: %s",
                    status, result.get("error", ""),
                )

        except Exception as e:
            logger.error("Scheduler: retraining failed: %s", e, exc_info=True)
        finally:
            await db_session.close()

    async def trigger_immediate_retraining(self) -> dict:
        """Manually trigger retraining outside the schedule."""
        db_session = await self._get_db_session()
        try:
            training_service = TrainingService(db_session=db_session)
            if training_service.is_training:
                return {"status": "skipped", "reason": "Training already in progress"}
            result = await training_service.run_training()
            return {"status": "completed", "result": result}
        except Exception as e:
            return {"status": "failed", "error": str(e)}
        finally:
            await db_session.close()