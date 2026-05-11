"""Model selection logic — picks the best forecast model per symbol based on data availability."""

import logging
from datetime import date, timedelta
from typing import Dict, Optional

from app.core.forecast_config import TFT as tft_cfg, PATCH_TST as ptst_cfg, ENSEMBLE as ensemble_cfg

logger = logging.getLogger(__name__)


class ModelSelectionResult:
    """Result of model selection for a symbol."""

    def __init__(
        self,
        model_type: str,  # "transformer-tft", "patchtst", "statistical", "fallback"
        model_version: str,
        data_quality: str,  # "excellent", "good", "limited", "none"
        reason: str,
    ):
        self.model_type = model_type
        self.model_version = model_version
        self.data_quality = data_quality
        self.reason = reason

    def __repr__(self) -> str:
        return (
            f"ModelSelectionResult(type={self.model_type}, "
            f"version={self.model_version}, "
            f"quality={self.data_quality})"
        )


def get_best_model_for_symbol(
    symbol: str,
    n_eod_bars: int,
    has_features: bool = False,
) -> ModelSelectionResult:
    """
    Determine the best forecast model type for a symbol based on available data.

    Updated selection logic (v1.2 — added SARIMA):
    - n_eod_bars ≥ 504 (2 years)  → transformer-tft (primary DL)
    - n_eod_bars ≥ 60             → sarima (captures weekly/monthly seasonality)
    - n_eod_bars ≥ 20             → statistical-v1.1 (geometric random walk)
    - n_eod_bars < 20             → fallback (no data)

    Args:
        symbol: Ticker symbol.
        n_eod_bars: Number of EOD price bars available.
        has_features: Whether feature store data (RSI, sentiment) is available.

    Returns:
        ModelSelectionResult with the recommended model type and version.
    """
    sym_upper = symbol.upper()

    if n_eod_bars >= tft_cfg.min_train_samples:
        # Excellent data: use TFT (deep learning)
        return ModelSelectionResult(
            model_type="transformer-tft",
            model_version="transformer-tft-v1.0",
            data_quality="excellent",
            reason=f"{sym_upper}: {n_eod_bars} bars ≥ {tft_cfg.min_train_samples} → TFT",
        )

    elif n_eod_bars >= 60:
        # Good data: use SARIMA (captures seasonality, no training required)
        return ModelSelectionResult(
            model_type="sarima",
            model_version="sarima-v1.0",
            data_quality="good",
            reason=f"{sym_upper}: {n_eod_bars} bars ≥ 60 → SARIMA",
        )

    elif n_eod_bars >= 20:
        # Limited data: use statistical model (geometric random walk)
        return ModelSelectionResult(
            model_type="statistical",
            model_version="statistical-v1.1",
            data_quality="limited",
            reason=f"{sym_upper}: {n_eod_bars} bars ≥ 20 → statistical",
        )

    else:
        # No useful data: fallback (zero prices)
        return ModelSelectionResult(
            model_type="fallback",
            model_version="fallback-v1.0",
            data_quality="none",
            reason=f"{sym_upper}: {n_eod_bars} bars < 20 → fallback (no data)",
        )


def should_use_ensemble(symbol: str, n_eod_bars: int, has_tft: bool = False) -> bool:
    """
    Determine if ensemble forecasting should be used for a symbol.
    Returns True only when both TFT and statistical models are available.
    """
    return n_eod_bars >= tft_cfg.min_train_samples and has_tft


def get_model_version_string(
    model_type: str,
    major: int = 1,
    minor: int = 0,
) -> str:
    """Generate a standardized version string for a model."""
    return f"{model_type}-v{major}.{minor}"