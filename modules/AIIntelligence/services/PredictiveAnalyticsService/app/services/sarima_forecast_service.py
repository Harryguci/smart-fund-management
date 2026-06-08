"""SARIMA-based price forecast service.

Provides PriceForecastService-compatible interface using SARIMA models
with automatic order selection and prediction intervals.
"""

import asyncio
import logging
from datetime import date, datetime, timedelta
from typing import Any, Dict, List, Optional

import numpy as np

from app.db.repositories.feature_store import FeatureStoreRepository
from app.models.sarima_model import generate_sarima_forecast, invalidate_sarima_cache
from app.services.forecast_visualization import build_forecast_chart_data, render_forecast_chart
from app.schemas.price import PriceForecastPoint, PriceForecastResponse
from app.services.market_data_client import fetch_eod_bars

logger = logging.getLogger(__name__)


class SarimaForecastService:
    """
    SARIMA-based forecast service.

    Fits a SARIMA model on-demand using the latest EOD price data,
    generates multi-horizon forecasts with native 95% prediction intervals.

    This service is **stateless** — each call re-fits if cache is cold.
    """

    def __init__(self, repository: FeatureStoreRepository):
        self.repository = repository

    async def get_price_forecast(
        self,
        symbol: str,
        horizon_days: int = 30,
        horizon_tier: Optional[str] = None,
        include_confidence: bool = True,
        force_refresh: bool = False,
        bearer_token: Optional[str] = None,
    ) -> PriceForecastResponse:
        """
        Generate a SARIMA-based price forecast.

        Steps:
        1. Fetch EOD bars (last 2 years for seasonality detection).
        2. Extract close prices.
        3. Run SARIMA auto-order selection + fit + forecast.
        4. Build response with quantile-based confidence intervals.

        Args:
            symbol: Ticker symbol.
            horizon_days: Forecast horizon (1–90).
            include_confidence: Whether to include confidence intervals.
            force_refresh: If True, invalidate SARIMA cache for this symbol.

        Returns:
            PriceForecastResponse with SARIMA forecast.
        """
        sym_upper = symbol.upper()

        # 1. Fetch historical data
        eod_bars = await fetch_eod_bars(
            symbol,
            bearer_token=bearer_token or "",
            from_date=(date.today() - timedelta(days=730)),
            limit=600,
        )

        if not eod_bars or len(eod_bars) < 10:
            logger.warning("Insufficient EOD data for SARIMA %s: %d bars", sym_upper, len(eod_bars or []))
            return self._generate_fallback(sym_upper, horizon_days)

        # 2. Extract close prices
        closes = []
        for bar in eod_bars:
            try:
                c = float(bar.get("close", 0) or bar.get("Close", 0))
                if c > 0:
                    closes.append(c)
            except (ValueError, TypeError):
                continue

        if len(closes) < 10:
            logger.warning("Insufficient valid close prices for SARIMA %s: %d", sym_upper, len(closes))
            return self._generate_fallback(sym_upper, horizon_days)

        close_prices = np.array(closes, dtype=np.float64)

        # 3. Optionally invalidate cache
        if force_refresh:
            invalidate_sarima_cache(symbol=sym_upper)

        # 4. Generate SARIMA forecast (CPU-heavy grid search — must not block the event loop)
        try:
            forecast = await asyncio.to_thread(
                generate_sarima_forecast,
                close_prices,
                sym_upper,
                horizon_days,
                not force_refresh,
            )
        except Exception as e:
            logger.error("SARIMA forecast failed for %s: %s", sym_upper, e, exc_info=True)
            return self._generate_fallback(sym_upper, horizon_days)

        # 5. Build response
        points_data = forecast["points"]
        current_price = forecast["current_price"]
        order = forecast.get("order", (1, 1, 1))
        seasonal_order = forecast.get("seasonal_order", (0, 0, 0, 0))
        model_version = forecast["model_version"]
        historical_prices = closes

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
            "SARIMA forecast for %s: order=%s, seasonal=%s, horizon=%dd, bars=%d",
            sym_upper, order, seasonal_order, horizon_days, len(closes),
        )

        chart_path = await asyncio.to_thread(
            render_forecast_chart,
            sym_upper,
            current_price,
            points_data,
            historical_prices,
        )

        return PriceForecastResponse(
            symbol=sym_upper,
            generated_at=generated_at,
            horizon_days=horizon_days,
            horizon_tier=horizon_tier,
            current_price=current_price,
            points=points,
            model_version=model_version,
            confidence_level=0.95,
            chart_data=build_forecast_chart_data(
                symbol=sym_upper,
                current_price=current_price,
                forecast_points=points_data,
                historical_prices=historical_prices,
            ),
            chart_path=chart_path,
            chart_paths=[chart_path] if chart_path else [],
        )

    def _generate_fallback(self, symbol: str, horizon_days: int) -> PriceForecastResponse:
        """
        Generate a fallback forecast when SARIMA cannot be fitted.
        Uses the statistical model's fallback (geometric random walk via PriceForecastService).
        """
        from app.services.price_forecast_service import PriceForecastService
        logger.warning("SARIMA cannot generate forecast for %s, delegating to statistical fallback", symbol)
        # Create a lightweight statistical service just for fallback
        service = PriceForecastService(self.repository)
        return service._generate_fallback_forecast(symbol, horizon_days)


async def get_sarima_forecast_service(
    db_session,
) -> SarimaForecastService:
    """Factory function for creating SarimaForecastService."""
    from app.db.repositories.feature_store import FeatureStoreRepository
    repo = FeatureStoreRepository(db_session)
    return SarimaForecastService(repository=repo)
