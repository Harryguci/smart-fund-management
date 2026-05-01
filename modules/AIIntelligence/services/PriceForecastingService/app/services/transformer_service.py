from datetime import datetime, timedelta
from typing import List, Dict, Any, Optional
import numpy as np
import logging

from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_repository import ForecastRepository
from app.ml.time_series_transformer import TimeSeriesTransformerForecaster
from app.core.config import settings

logger = logging.getLogger(__name__)

class TransformerForecastService:
    """Service to coordinate Transformer-based forecasting."""
    
    def __init__(
        self, 
        feature_store: FeatureStoreRepository,
        forecast_repo: ForecastRepository,
        device: str = "cpu"
    ):
        self.feature_store = feature_store
        self.forecast_repo = forecast_repo
        self.forecaster = TimeSeriesTransformerForecaster(
            prediction_horizon=5,
            context_length=60,
            device=device
        )

    async def generate_transformer_forecast(self, ticker: str, tenant_id: Optional[str] = None) -> Dict[str, Any]:
        """
        Generate a forecast using the Transformer model.
        """
        # 1. Fetch historical features from Feature Store
        # We need at least 60 days of data for the context window
        features = await self.feature_store.get_ticker_features(ticker, limit=60)
        
        if len(features) < 60:
            logger.warning(f"Insufficient data for {ticker}. Need 60, got {len(features)}")
            return {"error": "Insufficient data in feature store"}

        # 2. Prepare inputs
        tech_features = []
        embeddings = []
        
        for feat in features:
            tech = [
                float(feat.get('rsi14') or 0),
                float(feat.get('macd') or 0),
                float(feat.get('macd_signal') or 0),
                float(feat.get('macd_hist') or 0),
                float(feat.get('sentiment_score') or 0),
                float(feat.get('sentiment_count') or 0)
            ]
            tech_features.append(tech)
            
            embed = feat.get('embedding')
            if embed is None:
                embed = np.zeros(1024)
            else:
                embed = np.array(embed)
            embeddings.append(embed)
            
        tech_features = np.array(tech_features)
        embeddings = np.array(embeddings)

        # 3. Run Inference
        forecast_results = self.forecaster.forecast(tech_features, embeddings)

        # 4. Format for persistence
        # Note: In a real scenario, we'd map normalized predictions back to actual prices
        # For now, we'll return the raw forecast values (e.g., expected returns or indicators)
        
        predictions = []
        base_date = datetime.utcnow()
        for i, val in enumerate(forecast_results["mean_forecast"]):
            predictions.append({
                "date": (base_date + timedelta(days=i+1)).isoformat(),
                "predicted_price": float(val),
                "confidence_lower": float(forecast_results["lower_95"][i]),
                "confidence_upper": float(forecast_results["upper_95"][i])
            })

        # 5. Save to database
        await self.forecast_repo.save_forecast(
            tenant_id=tenant_id,
            symbol=ticker,
            current_price=tech_features[-1, 0], # Using last RSI as dummy 'current price'
            predictions=predictions,
            model_version="transformer-v1",
            confidence_score=0.85,
            models_used=["FinancialTransformer"]
        )

        return {
            "symbol": ticker,
            "forecasts": predictions,
            "model": "Transformer"
        }
