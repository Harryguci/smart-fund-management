"""Transformer-based price forecast service.

Provides the same interface as PriceForecastService but uses the trained
Temporal Fusion Transformer model for inference. Falls back to tabular
boosting, SARIMA, and then statistical forecasts if no trained TFT is
available.
"""

import logging
from datetime import date, datetime, timedelta
from typing import Any, Dict, List, Optional

from app.core.forecast_config import TFT as tft_cfg
from app.core.horizon_tiers import (
    ForecastHorizonTier,
    TIER_EOD_LOOKBACK_DAYS,
    tier_from_horizon_days,
)
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.models.model_registry import get_best_model_for_symbol
from app.models.tft_model import ModelRegistry as TFtModelRegistry, generate_tft_forecast
from app.models.tft_model import TemporalFusionTransformer
from app.schemas.price import PriceForecastPoint, PriceForecastResponse
from app.services.boosting_forecast_service import BoostingForecastService
from app.services.feature_pipeline import build_symbol_dataframe
from app.services.forecast_visualization import build_forecast_chart_data, render_forecast_chart
from app.services.horizon_forecast_strategy import (
    gather_multi_horizon_forecasts,
    select_model_for_tier,
)
from app.services.market_data_client import fetch_eod_bars
from app.services.price_forecast_service import PriceForecastService
from app.services.sarima_forecast_service import SarimaForecastService

logger = logging.getLogger(__name__)


class TransformerForecastService:
    """
    Price forecast orchestrator with multi-model fallback chain.

    Model priority:
    1. TFT (deep learning, requires trained model + >=504 bars)
    2. Boosting (XGBoost / LightGBM / RF on tabular features)
    3. SARIMA (seasonal ARIMA, requires >=60 bars, no training needed)
    4. Statistical (geometric random walk, always available)
    5. Hard fallback (zero prices, no data)
    """

    def __init__(
        self,
        feature_repo: FeatureStoreRepository,
        model_registry_repo: ForecastModelRegistry,
        statistical_service: PriceForecastService,
        boosting_service: BoostingForecastService,
    ):
        self.feature_repo = feature_repo
        self.model_registry_repo = model_registry_repo
        self.statistical_service = statistical_service
        self.boosting_service = boosting_service
        self.sarima_service = SarimaForecastService(repository=feature_repo)

    async def get_price_forecast(
        self,
        symbol: str,
        horizon_days: int = 30,
        horizon_tier: Optional[str] = None,
        include_confidence: bool = True,
        force_refresh: bool = False,
        bearer_token: Optional[str] = None,
        skip_sarima: bool = False,
        persist_forecast: bool = True,
    ) -> PriceForecastResponse:
        """Generate price forecast using the best available model for the horizon tier."""
        sym_upper = symbol.upper()
        tier_enum: Optional[ForecastHorizonTier] = None
        if horizon_tier:
            try:
                tier_enum = ForecastHorizonTier(horizon_tier.strip().lower())
            except ValueError:
                tier_enum = tier_from_horizon_days(horizon_days)
        elif tier_from_horizon_days(horizon_days):
            tier_enum = tier_from_horizon_days(horizon_days)

        lookback = TIER_EOD_LOOKBACK_DAYS.get(
            tier_enum or ForecastHorizonTier.MEDIUM, 730
        )
        eod_bars = await fetch_eod_bars(
            sym_upper,
            bearer_token=bearer_token or "",
            from_date=(date.today() - timedelta(days=lookback)),
            limit=600,
        )
        n_bars = len(eod_bars) if eod_bars else 0

        if tier_enum:
            selection = select_model_for_tier(sym_upper, n_bars, tier_enum)
        else:
            selection = get_best_model_for_symbol(sym_upper, n_bars)
        logger.info("Model selection for %s (tier=%s): %s", sym_upper, horizon_tier, selection)

        tier_value = tier_enum.value if tier_enum else None

        if selection.model_type == "transformer-tft":
            try:
                result = await self._try_tft_forecast(
                    symbol=sym_upper,
                    eod_bars=eod_bars,
                    horizon_days=horizon_days,
                    include_confidence=include_confidence,
                    horizon_tier=tier_value,
                )
                if result is not None:
                    return result
                logger.warning("TFT inference failed for %s, trying boosting", sym_upper)
            except Exception as e:
                logger.error("TFT inference error for %s: %s", sym_upper, e, exc_info=True)

        if selection.model_type in ("transformer-tft", "boosting"):
            try:
                result = await self.boosting_service.get_price_forecast(
                    symbol=sym_upper,
                    horizon_days=horizon_days,
                    horizon_tier=tier_value,
                    include_confidence=include_confidence,
                    force_refresh=force_refresh,
                    bearer_token=bearer_token,
                )
                if result and result.current_price > 0:
                    return result
                logger.warning("Boosting produced empty forecast for %s, trying SARIMA", sym_upper)
            except Exception as e:
                logger.error("Boosting inference error for %s: %s", sym_upper, e, exc_info=True)

        if not skip_sarima and selection.model_type in ("transformer-tft", "boosting", "sarima"):
            try:
                result = await self.sarima_service.get_price_forecast(
                    symbol=sym_upper,
                    horizon_days=horizon_days,
                    horizon_tier=tier_value,
                    include_confidence=include_confidence,
                    force_refresh=force_refresh,
                    bearer_token=bearer_token,
                )
                if result and result.current_price > 0:
                    return result
                logger.warning("SARIMA produced empty forecast for %s, falling back to statistical", sym_upper)
            except Exception as e:
                logger.error("SARIMA inference error for %s: %s", sym_upper, e, exc_info=True)

        logger.info("Using statistical forecast for %s (model_type=%s)", sym_upper, selection.model_type)
        return await self.statistical_service.get_price_forecast(
            symbol=symbol,
            horizon_days=horizon_days,
            horizon_tier=tier_value,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
            bearer_token=bearer_token,
            persist_forecast=persist_forecast,
        )

    async def get_multi_horizon_forecast(
        self,
        symbol: str,
        include_confidence: bool = True,
        force_refresh: bool = False,
        bearer_token: Optional[str] = None,
        skip_sarima: bool = False,
        persist_forecast: bool = True,
    ):
        """Generate forecasts for short, medium, and long tiers."""
        return await gather_multi_horizon_forecasts(
            self,
            symbol,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
            bearer_token=bearer_token,
            skip_sarima=skip_sarima,
            persist_forecast=persist_forecast,
        )

    async def _try_tft_forecast(
        self,
        symbol: str,
        eod_bars: List[Dict[str, Any]],
        horizon_days: int = 30,
        include_confidence: bool = True,
        horizon_tier: Optional[str] = None,
    ) -> Optional[PriceForecastResponse]:
        """Attempt to generate a TFT-based forecast. Returns None if not possible."""
        latest_version = TFtModelRegistry.get_latest_version()
        if latest_version is None:
            logger.info("No TFT model registered in memory for %s", symbol)
            return None

        model = TFtModelRegistry.get(latest_version)
        if model is None:
            return None

        features = await self.feature_repo.get_latest_features(symbol, limit=500)
        df = build_symbol_dataframe(symbol, eod_bars, features)
        if df is None or len(df) < 50:
            logger.warning("Insufficient feature data for TFT inference on %s", symbol)
            return None

        encoder_data = df.iloc[-tft_cfg.max_encoder_length:].copy()
        forecast = generate_tft_forecast(
            model=model,
            dataset=None,
            symbol=symbol,
            encoder_data=encoder_data,
            horizon_days=horizon_days,
        )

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

        historical_prices = [
            float(bar.get("close", 0) or bar.get("Close", 0) or 0)
            for bar in eod_bars
            if float(bar.get("close", 0) or bar.get("Close", 0) or 0) > 0
        ]
        generated_at = datetime.utcnow()
        chart_path = render_forecast_chart(
            symbol=symbol,
            current_price=current_price,
            forecast_points=points_data,
            historical_prices=historical_prices,
        )

        return PriceForecastResponse(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            horizon_tier=horizon_tier,
            current_price=current_price,
            points=points,
            model_version=model_version,
            confidence_level=0.95,
            chart_data=build_forecast_chart_data(
                symbol=symbol,
                current_price=current_price,
                forecast_points=points_data,
                historical_prices=historical_prices,
            ),
            chart_path=chart_path,
            chart_paths=[chart_path] if chart_path else [],
        )

    def get_available_model_types(self) -> List[str]:
        """List available model types that are loaded and ready."""
        types = ["statistical-v1.1", "boosting", "sarima-v1.0"]
        if TFtModelRegistry.get_latest_version() is not None:
            types.insert(0, "transformer-tft")
        return types
