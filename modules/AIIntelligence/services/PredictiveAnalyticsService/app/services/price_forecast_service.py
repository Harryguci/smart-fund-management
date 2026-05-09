import logging
import pandas as pd
import numpy as np
from datetime import date, datetime, timedelta, timezone
from typing import List, Dict, Any, Optional

from app.db.repositories.feature_store import FeatureStoreRepository
from app.integrations.redis_client import redis_client
from app.schemas.price import PriceForecastPoint, PriceForecastResponse
from app.core.config import settings

logger = logging.getLogger(__name__)

def _naive_utc_now() -> datetime:
    """Return a naive (no timezone) UTC datetime for DB storage."""
    return datetime.utcnow()

def _safe_float(value: Any, default: float = 0.0) -> float:
    """Convert value to float, replacing NaN/None with default."""
    if value is None or (isinstance(value, float) and np.isnan(value)):
        return default
    try:
        return float(value)
    except (ValueError, TypeError):
        return default

class PriceForecastService:
    def __init__(self, repository: FeatureStoreRepository):
        self.repository = repository

    async def get_price_forecast(
        self, 
        symbol: str, 
        horizon_days: int = 30,
        include_confidence: bool = True,
        force_refresh: bool = False
    ) -> PriceForecastResponse:
        """
        Generate or fetch price forecast for a symbol.
        UC 2.2.1 & 2.2.2
        """
        # 1. Try to fetch from DB first
        if not force_refresh:
            latest = await self.repository.get_latest_forecast(symbol)
            if latest:
                stored = latest.generated_at
                if hasattr(stored, 'tzinfo') and stored.tzinfo is not None:
                    stored_utc = stored
                else:
                    stored_utc = stored.replace(tzinfo=timezone.utc)
                if (datetime.now(timezone.utc) - stored_utc).total_seconds() < 3600:
                    logger.info("Using cached forecast for %s from %s", symbol, latest.generated_at)
                    return PriceForecastResponse(
                        symbol=latest.symbol,
                        generated_at=latest.generated_at,
                        horizon_days=latest.horizon_days,
                        current_price=latest.current_price,
                        points=[PriceForecastPoint(**p) for p in latest.forecast_data],
                        model_version=latest.model_version,
                        confidence_level=latest.confidence_level
                    )

        # 2. Fetch historical features
        features = await self.repository.get_latest_features(symbol, limit=60)
        if not features or len(features) < 10:
            logger.warning("Insufficient data for %s to generate forecast", symbol)
            return self._generate_fallback_forecast(symbol, horizon_days)

        # 3. Prepare data and generate trajectory
        df = pd.DataFrame([{
            "date": f.date,
            "rsi": f.rsi_14,
            "sentiment": f.sentiment_score
        } for f in reversed(features)])
        
        current_price = _safe_float(await self._get_live_price(symbol), 150.0)
        
        forecast_points = []
        last_date = df["date"].max()
        avg_sentiment = _safe_float(df["sentiment"].mean(), 0.0)
        base_growth = 0.0005 + (avg_sentiment * 0.001)
        
        # Compute volatility safely (handle NaN from std())
        if not df["rsi"].isna().all():
            rsi_std = _safe_float(df["rsi"].std(), 0.02)
        else:
            rsi_std = 0.02
        volatility = rsi_std / 100.0
        
        generated_at = _naive_utc_now()
        
        for i in range(1, horizon_days + 1):
            target_date = last_date + timedelta(days=i)
            pred_price = current_price * (1 + base_growth * i)
            spread = pred_price * volatility * (i ** 0.5)  # Avoid np.sqrt to prevent NaN
            
            ts = date(target_date.year, target_date.month, target_date.day).isoformat() + "T00:00:00Z"
            
            forecast_points.append({
                "timestamp": ts,
                "predicted_price": round(pred_price, 2),
                "confidence_lower": round(pred_price - spread, 2) if include_confidence else None,
                "confidence_upper": round(pred_price + spread, 2) if include_confidence else None
            })

        # 4. Persist to DB
        await self.repository.save_forecast(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            model_version="statistical-v1.0",
            current_price=current_price,
            forecast_data=forecast_points,
            confidence_level=settings.CONFIDENCE_LEVEL
        )

        return PriceForecastResponse(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            current_price=current_price,
            points=[PriceForecastPoint(**p) for p in forecast_points],
            model_version="statistical-v1.0",
            confidence_level=settings.CONFIDENCE_LEVEL
        )

    async def _get_live_price(self, symbol: str) -> float:
        cached_price = await redis_client.get(f"price:{symbol.upper()}")
        if cached_price:
            try:
                return float(cached_price)
            except ValueError:
                pass
        return 150.0

    def _generate_fallback_forecast(self, symbol: str, horizon_days: int) -> PriceForecastResponse:
        current_price = 100.0
        points = []
        now = date.today()
        for i in range(1, horizon_days + 1):
            d = now + timedelta(days=i)
            ts = d.isoformat() + "T00:00:00Z"
            points.append({
                "timestamp": ts,
                "predicted_price": round(current_price * (1 + 0.001 * i), 2),
                "confidence_lower": round(current_price * (1 - 0.01 * i), 2),
                "confidence_upper": round(current_price * (1 + 0.02 * i), 2)
            })
        generated_at = _naive_utc_now()
        return PriceForecastResponse(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            current_price=current_price,
            points=[PriceForecastPoint(**p) for p in points],
            model_version="fallback-v1.0"
        )
