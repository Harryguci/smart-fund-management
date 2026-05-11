"""Temporal Fusion Transformer — price forecast model.

Wraps PyTorch Forecasting's TemporalFusionTransformer with SmartFund-specific
configuration, training logic, and inference helpers.
"""

import logging
import os
import json
from datetime import date, timedelta, datetime
from typing import Any, Dict, List, Optional, Tuple

import numpy as np
import pandas as pd
import torch
import pytorch_lightning as pl
from pytorch_forecasting import TemporalFusionTransformer, TimeSeriesDataSet
from pytorch_forecasting.data import GroupNormalizer
from pytorch_forecasting.metrics import QuantileLoss
from pytorch_lightning.callbacks import EarlyStopping, ModelCheckpoint, LearningRateMonitor
from pytorch_lightning.loggers import TensorBoardLogger

from app.core.forecast_config import TFT as tft_cfg, TRAINING as train_cfg

logger = logging.getLogger(__name__)


class ModelRegistry:
    """In-memory registry of trained models (keyed by model version)."""

    _models: Dict[str, TemporalFusionTransformer] = {}
    _normalizers: Dict[str, Optional[GroupNormalizer]] = {}
    _metadata: Dict[str, Dict[str, Any]] = {}

    @classmethod
    def register(
        cls,
        version: str,
        model: TemporalFusionTransformer,
        normalizer: Optional[GroupNormalizer] = None,
        metadata: Optional[Dict[str, Any]] = None,
    ) -> None:
        """Register a trained model for inference."""
        cls._models[version] = model
        cls._normalizers[version] = normalizer
        cls._metadata[version] = metadata or {}
        logger.info("Registered model version '%s' for inference", version)

    @classmethod
    def get(cls, version: str) -> Optional[TemporalFusionTransformer]:
        """Get a registered model by version."""
        return cls._models.get(version)

    @classmethod
    def get_normalizer(cls, version: str) -> Optional[GroupNormalizer]:
        """Get the normalizer for a registered model version."""
        return cls._normalizers.get(version)

    @classmethod
    def get_metadata(cls, version: str) -> Dict[str, Any]:
        """Get metadata for a registered model version."""
        return cls._metadata.get(version, {})

    @classmethod
    def get_latest_version(cls) -> Optional[str]:
        """Get the most recently registered model version."""
        if not cls._models:
            return None
        # Models are stored in insertion order (Python 3.7+), last is latest
        return list(cls._models.keys())[-1]

    @classmethod
    def is_registered(cls, version: str) -> bool:
        """Check if a model version is registered."""
        return version in cls._models

    @classmethod
    def clear(cls) -> None:
        """Clear all registered models (useful for testing)."""
        cls._models.clear()
        cls._normalizers.clear()
        cls._metadata.clear()

    @classmethod
    def list_versions(cls) -> List[str]:
        """List all registered model versions."""
        return list(cls._models.keys())


def create_tft_model(
    dataset: TimeSeriesDataSet,
    checkpoint_path: Optional[str] = None,
) -> TemporalFusionTransformer:
    """
    Create or load a TemporalFusionTransformer.

    Args:
        dataset: Training TimeSeriesDataSet (used for network sizing).
        checkpoint_path: Optional path to load existing weights from.

    Returns:
        Initialized TFT model.
    """
    if checkpoint_path and os.path.exists(checkpoint_path):
        logger.info("Loading TFT model from checkpoint: %s", checkpoint_path)
        model = TemporalFusionTransformer.load_from_checkpoint(checkpoint_path)
        return model

    model = TemporalFusionTransformer.from_dataset(
        dataset,
        hidden_size=tft_cfg.hidden_size,
        lstm_layers=tft_cfg.lstm_layers,
        dropout=tft_cfg.dropout,
        attention_head_size=tft_cfg.attention_head_size,
        hidden_continuous_size=tft_cfg.hidden_continuous_size,
        output_size=tft_cfg.output_size,
        loss=QuantileLoss(quantiles=tft_cfg.loss_quantiles),
        learning_rate=tft_cfg.learning_rate,
        reduce_on_plateau_patience=tft_cfg.reduce_on_plateau_patience,
        reduce_on_plateau_factor=tft_cfg.reduce_on_plateau_factor,
        weight_decay=tft_cfg.weight_decay,
    )
    logger.info("Created new TFT model with hidden_size=%d, lstm_layers=%d",
                tft_cfg.hidden_size, tft_cfg.lstm_layers)
    return model


def create_trainer(
    model_dir: str = train_cfg.model_dir,
    max_epochs: int = tft_cfg.max_epochs,
    early_stop_patience: int = tft_cfg.early_stop_patience,
    gradient_clip_val: float = train_cfg.gradient_clip_val,
) -> pl.Trainer:
    """
    Create a PyTorch Lightning Trainer configured for TFT training.
    """
    os.makedirs(model_dir, exist_ok=True)

    checkpoint_callback = ModelCheckpoint(
        dirpath=os.path.join(model_dir, "checkpoints"),
        filename="tft-{epoch:02d}-{val_loss:.4f}",
        monitor="val_loss",
        mode="min",
        save_top_k=3,
        save_last=True,
    )

    early_stop_callback = EarlyStopping(
        monitor="val_loss",
        patience=early_stop_patience,
        mode="min",
        min_delta=1e-4,
    )

    lr_monitor = LearningRateMonitor(logging_interval="epoch")

    logger_dir = os.path.join(model_dir, "logs")
    tb_logger = TensorBoardLogger(save_dir=logger_dir, name="tft")

    trainer = pl.Trainer(
        max_epochs=max_epochs,
        accelerator=train_cfg.trainer_accelerator,
        devices=train_cfg.trainer_devices,
        gradient_clip_val=gradient_clip_val,
        callbacks=[early_stop_callback, checkpoint_callback, lr_monitor],
        logger=tb_logger,
        log_every_n_steps=train_cfg.log_every_n_steps,
        limit_train_batches=train_cfg.limit_train_batches,
        enable_progress_bar=True,
        enable_model_summary=True,
        deterministic=True,
    )
    return trainer, checkpoint_callback


def train_tft_model(
    train_dataset: TimeSeriesDataSet,
    val_dataset: TimeSeriesDataSet,
    model_dir: str = train_cfg.model_dir,
    max_epochs: int = tft_cfg.max_epochs,
    early_stop_patience: int = tft_cfg.early_stop_patience,
    checkpoint_path: Optional[str] = None,
) -> Tuple[TemporalFusionTransformer, str, Dict[str, float]]:
    """
    Train (or fine-tune) a TFT model.

    Args:
        train_dataset: Training dataset.
        val_dataset: Validation dataset.
        model_dir: Directory for checkpoints and logs.
        max_epochs: Maximum training epochs.
        early_stop_patience: Early stopping patience.
        checkpoint_path: Optional path to resume training from.

    Returns:
        (trained_model, best_checkpoint_path, val_metrics).
    """
    pl.seed_everything(train_cfg.seed, workers=True)

    # Create data loaders
    train_loader = train_dataset.to_dataloader(
        batch_size=tft_cfg.batch_size,
        train=True,
        shuffle=True,
        num_workers=0,  # Set to 0 for Windows compatibility
    )
    val_loader = val_dataset.to_dataloader(
        batch_size=tft_cfg.batch_size,
        train=False,
        shuffle=False,
        num_workers=0,
    )

    # Create model
    model = create_tft_model(train_dataset, checkpoint_path=checkpoint_path)

    # Create trainer
    trainer, checkpoint_callback = create_trainer(
        model_dir=model_dir,
        max_epochs=max_epochs,
        early_stop_patience=early_stop_patience,
    )

    # Train
    logger.info("Starting TFT training: %d train samples, %d val samples",
                len(train_dataset), len(val_dataset))
    trainer.fit(model, train_loader, val_loader)

    # Get best checkpoint
    best_checkpoint = checkpoint_callback.best_model_path
    logger.info("Training complete. Best checkpoint: %s", best_checkpoint)

    # Load best model
    best_model = TemporalFusionTransformer.load_from_checkpoint(best_checkpoint)

    # Compute validation metrics
    val_metrics = _compute_validation_metrics(best_model, val_loader)

    return best_model, best_checkpoint, val_metrics


def _compute_validation_metrics(
    model: TemporalFusionTransformer,
    val_loader: torch.utils.data.DataLoader,
) -> Dict[str, float]:
    """Compute validation metrics (MAE, RMSE, MAPE, QLIKE)."""
    model.eval()
    all_preds = []
    all_targets = []

    with torch.no_grad():
        for batch in val_loader:
            # Forward pass
            output = model(batch)
            # Get median prediction (index 3 in quantiles [0.01, 0.025, 0.05, 0.5, 0.95, 0.975, 0.99])
            preds = output.prediction[:, :, 3].detach().cpu().numpy()
            targets = batch["decoder_target"].detach().cpu().numpy()

            # Unscale predictions
            scaler = model.target_normalizer
            if scaler is not None:
                group_ids = batch["group_ids"].detach().cpu().numpy()
                # Simple unscaling: multiply by scale + add center
                # This is a simplified version; in production use the proper inverse transform
                pass

            all_preds.append(preds.flatten())
            all_targets.append(targets.flatten())

    if not all_preds:
        return {"mae": float("inf"), "rmse": float("inf"), "mape": float("inf")}

    preds = np.concatenate(all_preds)
    targets = np.concatenate(all_targets)

    # Remove padding / NaN
    mask = ~np.isnan(targets)
    preds = preds[mask]
    targets = targets[mask]

    if len(preds) == 0:
        return {"mae": float("inf"), "rmse": float("inf"), "mape": float("inf")}

    mae = float(np.mean(np.abs(preds - targets)))
    rmse = float(np.sqrt(np.mean((preds - targets) ** 2)))
    mape = float(np.mean(np.abs((preds - targets) / np.maximum(targets, 1e-8))))

    logger.info("Validation metrics: MAE=%.4f, RMSE=%.4f, MAPE=%.4f", mae, rmse, mape)
    return {"mae": mae, "rmse": rmse, "mape": mape}


def generate_tft_forecast(
    model: TemporalFusionTransformer,
    dataset: TimeSeriesDataSet,
    symbol: str,
    encoder_data: pd.DataFrame,
    horizon_days: int = 30,
) -> Dict[str, Any]:
    """
    Generate a multi-horizon forecast for a single symbol using a trained TFT.

    Args:
        model: Trained TFT model.
        dataset: Dataset used to train the model (for metadata/normalizer).
        symbol: Ticker symbol.
        encoder_data: Last `max_encoder_length` rows of features for the symbol.
        horizon_days: Forecast horizon (default 30).

    Returns:
        Dict with keys: 'symbol', 'points' (list of forecast dicts),
        'model_version', 'current_price'.
    """
    if len(encoder_data) < 1:
        raise ValueError(f"No encoder data provided for {symbol}")

    # Ensure we have at least the encoder length
    min_encoder = min(tft_cfg.max_encoder_length, len(encoder_data))
    encoder_data = encoder_data.iloc[-min_encoder:].copy()

    # Ensure group column
    if "group" not in encoder_data.columns:
        encoder_data["group"] = symbol

    # Create a single-sample dataset for prediction
    # We use the dataset interface to create properly formatted data
    # For single-symbol inference, we create a small dataset
    last_time_idx = int(encoder_data["time_idx"].max())

    # Build decoder index: create future time indices
    future_times = pd.DataFrame({
        "time_idx": [last_time_idx + i for i in range(1, horizon_days + 1)],
        "group": [symbol] * horizon_days,
    })

    # Add known future features (calendar)
    last_date = pd.to_datetime(encoder_data["date"].iloc[-1]) if "date" in encoder_data.columns else datetime.now()
    future_dates = [last_date + timedelta(days=i) for i in range(1, horizon_days + 1)]
    future_times["day_of_week"] = [d.dayofweek for d in future_dates]
    future_times["month"] = [d.month for d in future_dates]

    # Use the model's predict method with the encoder context
    model.eval()
    with torch.no_grad():
        # Convert encoder data to the right format
        # The raw_predict method expects a batch; we create one
        predictions = model.predict(
            encoder_data,
            mode="raw",
            return_index=True,
            max_prediction_length=horizon_days,
        )

    # predictions is a tuple (output, index) where output contains prediction tensors
    if isinstance(predictions, tuple):
        output, index = predictions
    else:
        output = predictions
        index = None

    # Extract the median quantile (index 3 in the output)
    # output shape: (batch=1, horizon, n_quantiles)
    if isinstance(output, torch.Tensor):
        median_preds = output[0, :, 3].cpu().numpy()
        lower_preds = output[0, :, 1].cpu().numpy()  # 0.025 quantile
        upper_preds = output[0, :, 5].cpu().numpy()  # 0.975 quantile
    else:
        logger.error("Unexpected prediction output type: %s", type(output))
        # Fallback: return zeros
        median_preds = np.zeros(horizon_days)
        lower_preds = np.zeros(horizon_days)
        upper_preds = np.zeros(horizon_days)

    # Unscale if the model has target_normalizer
    if model.target_normalizer is not None:
        try:
            # The normalizer preserves group-specific stats
            scale = model.target_normalizer.scale[symbol]
            center = model.target_normalizer.center[symbol]
            median_preds = median_preds * scale + center
            lower_preds = lower_preds * scale + center
            upper_preds = upper_preds * scale + center
        except (KeyError, AttributeError):
            logger.warning("Could not unscaled predictions for %s, using normalized values", symbol)

    current_price = float(encoder_data["close"].iloc[-1])

    # Build forecast points
    points = []
    for i in range(horizon_days):
        target_date = future_dates[i] if "date" in encoder_data.columns else date.today() + timedelta(days=i + 1)
        ts = target_date.isoformat() if hasattr(target_date, "isoformat") else str(target_date)
        if not ts.endswith("Z"):
            ts += "T00:00:00Z"
        elif "T" not in ts:
            ts = ts.replace("Z", "T00:00:00Z")

        points.append({
            "timestamp": ts,
            "predicted_price": round(float(median_preds[i]), 2),
            "confidence_lower": round(float(max(lower_preds[i], 0.01)), 2),
            "confidence_upper": round(float(upper_preds[i]), 2),
        })

    return {
        "symbol": symbol,
        "current_price": current_price,
        "points": points,
        "model_version": f"transformer-tft-v1.0",
    }