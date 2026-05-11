"""Training service for deep learning forecast models.

Orchestrates data collection, model training, checkpointing,
and model registry updates.
"""

import json
import logging
import os
import time
from datetime import datetime
from typing import Any, Dict, List, Optional, Tuple

import pandas as pd
import torch
from pytorch_forecasting import TemporalFusionTransformer, TimeSeriesDataSet
from sqlalchemy.ext.asyncio import AsyncSession

from app.core.forecast_config import TFT as tft_cfg, TRAINING as train_cfg
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.integrations.redis_client import redis_client
from app.models.tft_model import (
    ModelRegistry,
    create_tft_model,
    create_trainer,
    train_tft_model,
    generate_tft_forecast,
)
from app.services.feature_pipeline import (
    build_multi_symbol_dataset,
    create_tft_dataset,
    split_dataset,
)
from app.services.market_data_client import fetch_active_symbols

logger = logging.getLogger(__name__)


class TrainingService:
    """Background training orchestration for transformer forecast models."""

    def __init__(self, db_session: AsyncSession):
        self.session = db_session
        self.repo = FeatureStoreRepository(db_session)
        self.model_registry_repo = ForecastModelRegistry(db_session)
        self._is_training = False
        self._current_training_status: Dict[str, Any] = {}

    @property
    def is_training(self) -> bool:
        return self._is_training

    @property
    def training_status(self) -> Dict[str, Any]:
        return dict(self._current_training_status)

    async def run_training(
        self,
        symbols: Optional[List[str]] = None,
        force_retrain: bool = False,
        model_type: str = "transformer-tft",
    ) -> Dict[str, Any]:
        """
        Run the full training pipeline: collect data → build datasets → train → register.

        Args:
            symbols: List of symbols to train on. If None, fetches all active symbols.
            force_retrain: If True, retrain even if a model already exists.
            model_type: Type of model to train (default: "transformer-tft").

        Returns:
            Dict with training results: status, version, metrics, etc.
        """
        if self._is_training:
            raise RuntimeError("Training is already in progress")

        self._is_training = True
        start_time = time.time()
        model_version = f"{model_type}-v1.0-{datetime.utcnow().strftime('%Y%m%d-%H%M%S')}"
        self._current_training_status = {
            "status": "starting",
            "model_version": model_version,
            "started_at": datetime.utcnow().isoformat(),
            "symbols_count": 0,
        }

        try:
            # Step 1: Gather symbols
            if not symbols:
                symbols = await self._get_symbols()
            symbols = [s.strip().upper() for s in symbols if s]

            logger.info("Training pipeline started: %d symbols, model_type=%s", len(symbols), model_type)
            self._current_training_status["status"] = "collecting_data"
            self._current_training_status["symbols_count"] = len(symbols)

            # Step 2: Build multi-symbol dataset
            combined_df = await build_multi_symbol_dataset(
                symbols=symbols,
                repo=self.repo,
                min_bars=tft_cfg.min_train_samples,
            )

            if combined_df.empty:
                logger.warning("No symbols have sufficient data for training")
                self._current_training_status.update({
                    "status": "failed",
                    "error": "No symbols have sufficient data (>=504 bars)",
                })
                return dict(self._current_training_status)

            # Step 3: Create TFT dataset
            self._current_training_status["status"] = "creating_dataset"
            dataset, normalizer = create_tft_dataset(combined_df, training=True)

            # Step 4: Split into train/val/test
            train_dataset, val_dataset, test_dataset = split_dataset(
                dataset,
                val_ratio=tft_cfg.val_ratio,
                test_ratio=tft_cfg.test_ratio,
            )

            self._current_training_status.update({
                "status": "training",
                "train_samples": len(train_dataset),
                "val_samples": len(val_dataset),
                "test_samples": len(test_dataset),
                "symbols_qualified": len(combined_df["group"].unique()),
            })

            # Step 5: Train the model
            logger.info("Starting TFT model training...")
            best_model, best_checkpoint, val_metrics = await self._run_tft_training(
                train_dataset=train_dataset,
                val_dataset=val_dataset,
                model_version=model_version,
            )

            elapsed = time.time() - start_time
            self._current_training_status.update({
                "status": "completed",
                "model_version": model_version,
                "checkpoint_path": best_checkpoint,
                "val_metrics": val_metrics,
                "training_duration_seconds": round(elapsed, 2),
            })

            # Step 6: Register model in memory
            hyperparams = {
                "hidden_size": tft_cfg.hidden_size,
                "lstm_layers": tft_cfg.lstm_layers,
                "dropout": tft_cfg.dropout,
                "attention_head_size": tft_cfg.attention_head_size,
                "max_encoder_length": tft_cfg.max_encoder_length,
                "max_prediction_length": tft_cfg.max_prediction_length,
                "batch_size": tft_cfg.batch_size,
                "learning_rate": tft_cfg.learning_rate,
            }

            ModelRegistry.register(
                version=model_version,
                model=best_model,
                normalizer=normalizer,
                metadata={
                    "symbols_trained": list(combined_df["group"].unique()),
                    "val_metrics": val_metrics,
                    "hyperparams": hyperparams,
                },
            )

            # Step 7: Persist to database
            symbols_trained = list(combined_df["group"].unique())
            await self.model_registry_repo.save_model_record(
                model_version=model_version,
                model_type=model_type,
                checkpoint_path=best_checkpoint,
                symbols_trained=symbols_trained,
                train_metrics={"samples": len(train_dataset)},
                val_metrics=val_metrics,
                hyperparams=hyperparams,
                status="completed",
            )

            logger.info(
                "Training completed successfully: version=%s, duration=%.1fs, "
                "MAE=%.4f, RMSE=%.4f, MAPE=%.4f",
                model_version, elapsed,
                val_metrics.get("mae", float("nan")),
                val_metrics.get("rmse", float("nan")),
                val_metrics.get("mape", float("nan")),
            )

            return dict(self._current_training_status)

        except Exception as e:
            elapsed = time.time() - start_time
            logger.error("Training failed after %.1fs: %s", elapsed, e, exc_info=True)
            self._current_training_status.update({
                "status": "failed",
                "error": str(e),
                "training_duration_seconds": round(elapsed, 2),
            })
            return dict(self._current_training_status)

        finally:
            self._is_training = False

    async def _run_tft_training(
        self,
        train_dataset: TimeSeriesDataSet,
        val_dataset: TimeSeriesDataSet,
        model_version: str,
    ) -> Tuple[TemporalFusionTransformer, str, Dict[str, float]]:
        """Run the actual TFT training loop with checkpointing."""
        model_dir = os.path.join(train_cfg.model_dir, model_version)
        os.makedirs(model_dir, exist_ok=True)

        model, checkpoint_path, val_metrics = train_tft_model(
            train_dataset=train_dataset,
            val_dataset=val_dataset,
            model_dir=model_dir,
            max_epochs=tft_cfg.max_epochs,
            early_stop_patience=tft_cfg.early_stop_patience,
        )

        return model, checkpoint_path, val_metrics

    async def _get_symbols(self) -> List[str]:
        """Fetch active symbols from MarketDataService."""
        symbols = await fetch_active_symbols()
        if not symbols:
            # Fallback to default symbols
            symbols = ["VNM", "AAPL", "MSFT", "GOOGL", "AMZN", "META", "TSLA", "NVDA"]
            logger.warning("No active symbols from MarketDataService, using defaults: %s", symbols)
        return symbols

    async def load_latest_model(self) -> bool:
        """
        Load the latest trained model from the database into memory.
        Returns True if a model was loaded successfully.
        """
        record = await self.model_registry_repo.get_latest_active_model(
            model_type="transformer-tft"
        )
        if not record:
            logger.info("No trained TFT model found in database")
            return False

        checkpoint_path = record.checkpoint_path
        if not os.path.exists(checkpoint_path):
            logger.warning("Checkpoint not found on disk: %s", checkpoint_path)
            return False

        try:
            model = TemporalFusionTransformer.load_from_checkpoint(checkpoint_path)
            # Load the dataset's normalizer from the checkpoint
            normalizer = model.target_normalizer if hasattr(model, "target_normalizer") else None

            ModelRegistry.register(
                version=record.model_version,
                model=model,
                normalizer=normalizer,
                metadata={
                    "symbols_trained": record.symbols_trained,
                    "val_metrics": record.val_metrics,
                    "hyperparams": record.hyperparams,
                },
            )
            logger.info("Loaded TFT model from disk: version=%s path=%s",
                        record.model_version, checkpoint_path)
            return True

        except Exception as e:
            logger.error("Failed to load model from %s: %s", checkpoint_path, e, exc_info=True)
            return False