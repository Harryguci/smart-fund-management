"""
Client for the PriceForecastingService ML ensemble API.

Provides async HTTP integration to call the ML-based forecasting service.
Used by PredictiveAnalyticsService to enhance predictions with AI models.
"""

import logging
from typing import Dict, List, Optional, Any

import httpx

from app.core.config import settings

logger = logging.getLogger(__name__)


class PriceForecastingClient:
    """
    Async HTTP client for PriceForecastingService (Port 8005).
    
    Calls the ensemble forecast API to get ML-powered predictions
    and falls back gracefully when the service is unavailable.
    """

    def __init__(self, base_url: Optional[str] = None):
        self.base_url = (base_url or settings.PRICE_FORECASTING_SERVICE_URL or "").rstrip("/")
        self._timeout = httpx.Timeout(
            connect=5.0,
            read=30.0,
            write=5.0,
            pool=5.0
        )

    async def is_available(self) -> bool:
        """Check if the PriceForecastingService is reachable."""
        if not self.base_url:
            return False
        try:
            async with httpx.AsyncClient(timeout=self._timeout) as client:
                resp = await client.get(f"{self.base_url}/health")
                return resp.status_code == 200
        except Exception:
            return False

    async def get_ml_forecast(
        self,
        symbol: str,
        horizon: int = 30,
        include_confidence: bool = True,
        include_sentiment: bool = True,
        use_ensemble: bool = True
    ) -> Optional[Dict[str, Any]]:
        """
        Fetch ML ensemble forecast from PriceForecastingService.
        
        Args:
            symbol: Stock ticker symbol
            horizon: Forecast horizon in days
            include_confidence: Include confidence intervals
            include_sentiment: Include sentiment analysis
            use_ensemble: Use ensemble (True) or single model (False)
            
        Returns:
            Forecast result dict, or None if unavailable
        """
        if not self.base_url:
            logger.debug("PriceForecastingService URL not configured, skipping ML forecast")
            return None

        try:
            url = f"{self.base_url}/api/v1/forecast/price"
            payload = {
                "symbol": symbol.upper(),
                "horizon": horizon,
                "include_confidence": include_confidence,
                "include_technicals": True,
                "include_sentiment": include_sentiment,
                "use_ensemble": use_ensemble
            }

            async with httpx.AsyncClient(timeout=self._timeout) as client:
                resp = await client.post(url, json=payload)

                if resp.status_code == 200:
                    data = resp.json()
                    logger.info(
                        "ML forecast received for %s: model=%s, confidence=%.2f, models=%s",
                        symbol,
                        data.get("model_version", "unknown"),
                        data.get("confidence_score", 0),
                        data.get("models_used", [])
                    )
                    return data
                elif resp.status_code == 400:
                    logger.warning("ML forecast bad request for %s: %s", symbol, resp.text[:200])
                    return None
                else:
                    logger.warning("ML forecast HTTP %d for %s: %s", resp.status_code, symbol, resp.text[:200])
                    return None

        except httpx.TimeoutException:
            logger.warning("ML forecast timeout for %s after %.0fs", symbol, self._timeout.read)
            return None
        except httpx.ConnectError:
            logger.debug("Cannot connect to PriceForecastingService at %s", self.base_url)
            return None
        except Exception as e:
            logger.warning("ML forecast request failed for %s: %s", symbol, e)
            return None

    async def get_backtest(
        self,
        symbol: str,
        horizon: int = 5,
        window_size: int = 60
    ) -> Optional[Dict[str, Any]]:
        """
        Run backtest via PriceForecastingService.
        
        Args:
            symbol: Stock ticker symbol
            horizon: Forecast horizon for backtesting
            window_size: Training window size
            
        Returns:
            Backtest result dict, or None if unavailable
        """
        if not self.base_url:
            return None

        try:
            url = f"{self.base_url}/api/v1/backtest/run"
            payload = {
                "symbol": symbol.upper(),
                "horizon": horizon,
                "window_size": window_size,
                "step_size": 5
            }

            async with httpx.AsyncClient(timeout=self._timeout) as client:
                resp = await client.post(url, json=payload)

                if resp.status_code == 200:
                    return resp.json()
                else:
                    logger.warning("Backtest HTTP %d for %s", resp.status_code, symbol)
                    return None

        except Exception as e:
            logger.warning("Backtest request failed for %s: %s", symbol, e)
            return None

    async def get_model_weights(self) -> Optional[Dict[str, Any]]:
        """
        Get current ensemble model weights and performance scores.
        
        Returns:
            Model weights dict, or None if unavailable
        """
        if not self.base_url:
            return None

        try:
            url = f"{self.base_url}/api/v1/backtest/weights"
            async with httpx.AsyncClient(timeout=self._timeout) as client:
                resp = await client.get(url)
                if resp.status_code == 200:
                    return resp.json()
                return None
        except Exception as e:
            logger.warning("Model weights request failed: %s", e)
            return None


# Singleton instance
price_forecasting_client = PriceForecastingClient()