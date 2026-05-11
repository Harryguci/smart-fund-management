"""Transformer-based price forecast service.

Provides the same interface as PriceForecastService but uses the trained
Temporal Fusion Transformer model for inference. Falls back to statistical
model if no trained TFT is available.
"""

import logging
from datetime import date, datetime, timedelta, timezone
from typing import Any, Dict, List, Optional

import pandas as pd

from app.core.forecast_config import TFT as tft_cfg
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.models.model_registry import get_best_model_for_symbol
from app.models.tft_model import ModelRegistry as TFtModelRegistry, generate_tft_forecast
from app.models.tft_model import TemporalFusionTransformer
from app.schemas.price import PriceForecastPoint, PriceForecastResponse
from app.services.feature_pipeline import build_symbol_dataframe
from app.services.market_data_client import fetch_eod_bars
from app.services.price_forecast_service import PriceForecastService
from app.services.sarima_forecast_service import SarimaForecastService

logger = logging.getLogger(__name__)


class TransformerForecastService:
    """
    Price forecast orchestrator with multi-model fallback chain.

    Model priority:
    1. TFT (deep learning, requires trained model + ≥504 bars)
    2. SARIMA (seasonal ARIMA, requires ≥60 bars, no training needed)
    3. Statistical (geometric random walk, always available)
    4. Hard fallback (zero prices, no data)
    """

    def __init__(
        self,
        feature_repo: FeatureStoreRepository,
        model_registry_repo: ForecastModelRegistry,
        statistical_service: PriceForecastService,
    ):
        self.feature_repo = feature_repo
        self.model_registry_repo = model_registry_repo
        self.statistical_service = statistical_service
        self.sarima_service = SarimaForecastService(repository=feature_repo)

    async def get_price_forecast(
        self,
        symbol: str,
        horizon_days: int = 30,
        include_confidence: bool = True,
        force_refresh: bool = False,
    ) -> PriceForecastResponse:
        """
        Generate price forecast using the best available model.

        Fallback chain: TFT → SARIMA → Statistical → Hard fallback
        """
        sym_upper = symbol.upper()

        # Step 1: Determine how much data we have for this symbol
        eod_bars = await fetch_eod_bars(
            symbol,
            bearer_token="",
            from_date=(date.today() - timedelta(days=730)),
            limit=600,
        )
        n_bars = len(eod_bars) if eod_bars else 0

        # Step 2: Select best model type
        selection = get_best_model_for_symbol(sym_upper, n_bars)
        logger.info("Model selection for %s: %s", sym_upper, selection)

        # Step 3: Try TFT if selected
        if selection.model_type == "transformer-tft":
            try:
                result = await self._try_tft_forecast(
                    symbol=sym_upper,
                    eod_bars=eod_bars,
                    horizon_days=horizon_days,
                    include_confidence=include_confidence,
                )
                if result is not None:
                    return result
                logger.warning("TFT inference failed for %s, trying SARIMA", sym_upper)
            except Exception as e:
                logger.error("TFT inference error for %s: %s", sym_upper, e, exc_info=True)

        # Step 4: Try SARIMA (works for ≥60 bars, no training required)
        if selection.model_type in ("transformer-tft", "sarima"):
            try:
                result = await self.sarima_service.get_price_forecast(
                    symbol=sym_upper,
                    horizon_days=horizon_days,
                    include_confidence=include_confidence,
                    force_refresh=force_refresh,
                )
                # Check if result is a real forecast (not fallback with all zeros)
                if result and result.current_price > 0:
                    return result
                logger.warning("SARIMA produced empty forecast for %s, falling back to statistical", sym_upper)
            except Exception as e:
                logger.error("SARIMA inference error for %s: %s", sym_upper, e, exc_info=True)

        # Step 5: Fallback to statistical model (geometric random walk)
        logger.info("Using statistical forecast for %s (model_type=%s)",
                    sym_upper, selection.model_type)
        return await self.statistical_service.get_price_forecast(
            symbol=symbol,
            horizon_days=horizon_days,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
        )

    async def _try_tft_forecast(
        self,
        symbol: str,
        eod_bars: List[Dict[str, Any]],
        horizon_days: int = 30,
        include_confidence: bool = True,
    ) -> Optional[PriceForecastResponse]:
        """
        Attempt to generate a TFT-based forecast. Returns None if not possible.
        """
        # Get the latest registered TFT model version
        latest_version = TFtModelRegistry.get_latest_version()
        if latest_version is None:
            logger.info("No TFT model registered in memory for %s", symbol)
            # Try to load from disk
            return None

        model = TFtModelRegistry.get(latest_version)
        if model is None:
            return None

        # Build feature DataFrame for this symbol
        features = await self.feature_repo.get_latest_features(symbol, limit=500)

        df = build_symbol_dataframe(symbol, eod_bars, features)
        if df is None or len(df) < 50:
            logger.warning("Insufficient feature data for TFT inference on %s", symbol)
            return None

        # Get the last max_encoder_length rows for encoder context
        encoder_data = df.iloc[-tft_cfg.max_encoder_length:].copy()

        # Generate forecast
        forecast = generate_tft_forecast(
            model=model,
            dataset=None,  # Will be inferred from the model
            symbol=symbol,
            encoder_data=encoder_data,
            horizon_days=horizon_days,
        )

        # Build response
        current_price = forecast["current_price"]
        points_data = forecast["points"]
        model_version = forecast["model_version"]

        points = [
            PriceForecastPoint(
                timestamp=p["timestamp"],
                predicted_price=p["predicted_price"],
                confidence_lower=p["confidence_lower"] if include_confidence else None,
                confidence_upper=p["confidence_upper"] if include_confidence else None,
            )
            for p in points_data
        ]

        generated_at = datetime.utcnow()

        logger.info(
            "TFT forecast generated for %s: model=%s, horizon=%dd, current_price=%.2f",
            symbol, model_version, horizon_days, current_price,
        )

        return PriceForecastResponse(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            current_price=current_price,
            points=points,
            model_version=model_version,
            confidence_level=0.95,
        )

    def get_available_model_types(self) -> List[str]:
        """List available model types that are loaded and ready."""
        types = ["statistical-v1.1"]
        if TFtModelRegistry.get_latest_version() is not None:
            types.insert(0, "transformer-tft")
        return types