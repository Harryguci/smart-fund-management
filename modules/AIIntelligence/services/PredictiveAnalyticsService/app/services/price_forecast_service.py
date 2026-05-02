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
            if latest and (datetime.now(timezone.utc) - latest.generated_at.replace(tzinfo=timezone.utc)).total_seconds() < 3600:
                logger.info("Using cached forecast for %s from %s", symbol, latest.generated_at)
                return PriceForecastResponse(
                    symbol=latest.symbol,
                    generated_at=latest.generated_at.replace(tzinfo=timezone.utc),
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
        
        current_price = await self._get_live_price(symbol)
        
        forecast_points = []
        last_date = df["date"].max()
        avg_sentiment = df["sentiment"].mean() or 0.0
        base_growth = 0.0005 + (avg_sentiment * 0.001)
        volatility = df["rsi"].std() / 100.0 if not df["rsi"].isna().all() else 0.02
        
        generated_at = datetime.now(timezone.utc)
        
        for i in range(1, horizon_days + 1):
            target_date = last_date + timedelta(days=i)
            pred_price = current_price * (1 + base_growth * i)
            spread = pred_price * volatility * np.sqrt(i)
            
            ts = datetime(target_date.year, target_date.month, target_date.day, tzinfo=timezone.utc).isoformat().replace("+00:00", "Z")
            
            forecast_points.append(PriceForecastPoint(
                timestamp=ts,
                predicted_price=round(pred_price, 2),
                confidence_lower=round(pred_price - spread, 2) if include_confidence else None,
                confidence_upper=round(pred_price + spread, 2) if include_confidence else None
            ).model_dump())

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
            ts = datetime(d.year, d.month, d.day, tzinfo=timezone.utc).isoformat().replace("+00:00", "Z")
            points.append(PriceForecastPoint(
                timestamp=ts,
                predicted_price=current_price * (1 + 0.001 * i),
                confidence_lower=current_price * (1 - 0.01 * i),
                confidence_upper=current_price * (1 + 0.02 * i)
            ))
        return PriceForecastResponse(
            symbol=symbol,
            generated_at=datetime.now(timezone.utc),
            horizon_days=horizon_days,
            current_price=current_price,
            points=points,
            model_version="fallback-v1.0"
        )
