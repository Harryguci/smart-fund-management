"""Forecast service for orchestrating price forecasting operations."""

import numpy as np
from typing import Dict, List, Optional
import logging
from datetime import datetime, timedelta

from app.ml.ensemble_forecaster import EnsembleForecaster
from app.integrations.market_data_client import MarketDataClient
from app.integrations.sentiment_client import SentimentClient
from app.core.config import settings

logger = logging.getLogger(__name__)


class ForecastService:
    """Orchestration service for price forecasting."""

    def __init__(self, forecaster: EnsembleForecaster):
        self.forecaster = forecaster
        self.market_client = MarketDataClient()
        self.sentiment_client = SentimentClient()

    async def generate_forecast(
        self,
        symbol: str,
        horizon: int,
        include_confidence: bool = True,
        include_sentiment: bool = True,
        use_ensemble: bool = True,
    ) -> Dict:
        """
        Generate price forecast for a symbol.
        
        Args:
            symbol: Stock ticker symbol
            horizon: Forecast horizon in days
            include_confidence: Whether to include confidence intervals
            include_sentiment: Whether to include sentiment analysis
            use_ensemble: Whether to use ensemble model (otherwise single model)
            
        Returns:
            Dictionary with forecast results
        """
        try:
            # 1. Fetch historical OHLCV from EOD bars (same source as frontend chart)
            logger.info(f"Fetching EOD bars for {symbol}")
            raw_history = await self.market_client.get_eod_bars(symbol, days=365, limit=500)
            historical_np = self._to_numpy(raw_history)  # shape (N, 5): O,H,L,C,V
            
            if len(historical_np) < 10:
                raise ValueError(f"Insufficient historical data for {symbol}: {len(historical_np)} records")
            
            # 2. Get current price from latest historical data
            current_price = historical_np[-1, 3] if historical_np.shape[1] > 3 else historical_np[-1]
            
            # 3. Optional sentiment data
            sentiment_data = None
            if include_sentiment:
                try:
                    logger.info(f"Fetching sentiment data for {symbol}")
                    sentiment_data = await self.sentiment_client.get_ticker_sentiment(symbol, days=7)
                except Exception as e:
                    logger.warning(f"Failed to get sentiment data for {symbol}: {e}")
                    # Degrade gracefully - continue without sentiment
            
            # 4. Generate forecast using ensemble or single model
            logger.info(f"Generating forecast for {symbol} with horizon {horizon}")
            if use_ensemble and len(historical_np) >= 60:
                # Use ensemble if we have enough data
                result = self.forecaster.forecast(
                    symbol=symbol,
                    historical_data=historical_np,
                    technical_indicators=None,  # Will be calculated internally
                    sentiment_data=sentiment_data,
                    fundamental_data=None,
                    horizon=horizon,
                    include_confidence=include_confidence,
                )
                result["symbol"] = symbol
                result["current_price"] = float(current_price)
                
                # Ensure models_used and model_weights are included
                if "models_used" not in result:
                    result["models_used"] = ["ensemble"]
                if "model_weights" not in result:
                    result["model_weights"] = self.forecaster.weights
                    
            else:
                # Use Prophet-only fallback for short history or single-model mode
                logger.info(f"Using Prophet fallback for {symbol} (ensemble disabled or insufficient data)")
                result = self.forecaster._prophet_forecast(historical_np, horizon)
                result["symbol"] = symbol
                result["current_price"] = float(current_price)
                result["models_used"] = ["prophet"]
                result["model_weights"] = {"prophet": 1.0}
                result["confidence_score"] = result.get("confidence_score", 0.6)
                result["model_version"] = "prophet-v1.0.0"
                result["generated_at"] = datetime.utcnow().isoformat()
            
            # 5. Format predictions to match schema
            if "predictions" not in result:
                # Create predictions from forecast data
                predictions = []
                forecast_values = result.get("forecasts", [])
                if isinstance(forecast_values, np.ndarray):
                    forecast_values = forecast_values.tolist()
                
                for i in range(min(horizon, len(forecast_values))):
                    forecast_date = datetime.utcnow() + timedelta(days=i+1)
                    predicted_price = forecast_values[i] if isinstance(forecast_values, list) else current_price
                    
                    predictions.append({
                        'date': forecast_date.isoformat(),
                        'predicted_price': float(predicted_price),
                        'confidence_lower': float(predicted_price * 0.95) if include_confidence else None,
                        'confidence_upper': float(predicted_price * 1.05) if include_confidence else None
                    })
                
                result["predictions"] = predictions
            
            # 6. Add generated timestamp if not present
            if "generated_at" not in result:
                result["generated_at"] = datetime.utcnow().isoformat()
            
            # 7. Ensure confidence score is present
            if "confidence_score" not in result:
                result["confidence_score"] = 0.7
            
            logger.info(f"Forecast generated successfully for {symbol} with {len(result.get('predictions', []))} predictions")
            return result
            
        except Exception as e:
            logger.error(f"Failed to generate forecast for {symbol}: {e}", exc_info=True)
            # Return a fallback forecast with minimal data
            return self._create_fallback_forecast(symbol, horizon, current_price=100.0)

    def _to_numpy(self, raw_history: List[Dict]) -> np.ndarray:
        """
        Convert MarketDataClient response to (N, 5) OHLCV numpy array.
        
        Args:
            raw_history: List of historical price data dictionaries
            
        Returns:
            Numpy array with OHLCV data
        """
        rows = []
        
        for bar in sorted(
            raw_history,
            key=lambda b: b.get("barDate") or b.get("BarDate") or b.get("tsUtc") or b.get("TsUtc") or "",
        ):
            # Some upstream payloads include explicit nulls rather than omitting fields.
            last_price = self._coerce_float(
                bar.get("lastPrice"),
                bar.get("LastPrice"),
            )
            open_price = self._coerce_float(bar.get("open"), bar.get("Open"), last_price)
            high_price = self._coerce_float(bar.get("high"), bar.get("High"), last_price)
            low_price = self._coerce_float(bar.get("low"), bar.get("Low"), last_price)
            close_price = self._coerce_float(bar.get("close"), bar.get("Close"), last_price)
            volume = self._coerce_float(bar.get("volume"), default=0.0)

            if not any(value is not None for value in (open_price, high_price, low_price, close_price)):
                continue

            baseline_price = close_price or last_price or 0.0
            open_price = open_price if open_price is not None else baseline_price
            high_price = high_price if high_price is not None else baseline_price
            low_price = low_price if low_price is not None else baseline_price
            close_price = close_price if close_price is not None else baseline_price
            
            rows.append([open_price, high_price, low_price, close_price, volume])
        
        if not rows:
            # Return default array if no data
            return np.array([[0, 0, 0, 100, 0]])
        
        return np.array(rows)

    def _coerce_float(self, *values, default: Optional[float] = None) -> Optional[float]:
        """Return the first numeric-like value converted to float."""
        for value in values:
            if value is None or value == "":
                continue
            try:
                return float(value)
            except (TypeError, ValueError):
                continue
        return default

    def _create_fallback_forecast(self, symbol: str, horizon: int, current_price: float = 100.0) -> Dict:
        """
        Create a fallback forecast when real forecast generation fails.
        
        Args:
            symbol: Stock ticker symbol
            horizon: Forecast horizon in days
            current_price: Current price to use as baseline
            
        Returns:
            Fallback forecast dictionary
        """
        from datetime import datetime, timedelta
        
        predictions = []
        for i in range(horizon):
            forecast_date = datetime.utcnow() + timedelta(days=i+1)
            # Simple linear trend with noise
            predicted_price = current_price * (1 + 0.001 * (i + 1))
            
            predictions.append({
                'date': forecast_date.isoformat(),
                'predicted_price': round(predicted_price, 2),
                'confidence_lower': round(predicted_price * 0.95, 2),
                'confidence_upper': round(predicted_price * 1.05, 2)
            })
        
        return {
            'symbol': symbol,
            'current_price': current_price,
            'predictions': predictions,
            'model_version': 'fallback-v1.0.0',
            'generated_at': datetime.utcnow().isoformat(),
            'confidence_score': 0.5,
            'models_used': ['fallback'],
            'model_weights': {'fallback': 1.0}
        }
