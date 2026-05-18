import httpx
from typing import Optional, Dict, List
import logging

from app.core.config import settings

logger = logging.getLogger(__name__)


class SentimentClient:
    """
    Client for integrating with SentimentAnalysisService.
    
    This client fetches sentiment analysis data for stocks to be used
    in price forecasting and recommendation generation.
    """
    
    def __init__(self, base_url: Optional[str] = None):
        self.base_url = base_url or settings.SENTIMENT_SERVICE_URL
        self.client = httpx.AsyncClient(timeout=30.0)

    def _internal_url(self, path: str) -> str:
        base = (self.base_url or "").rstrip("/")
        return f"{base}/api/v1/internal/sentiment/{path.lstrip('/')}"
    
    async def get_ticker_sentiment(
        self, 
        symbol: str, 
        days: int = 7
    ) -> Dict:
        """
        Get aggregated sentiment for a ticker.
        
        Args:
            symbol: Stock ticker symbol
            days: Number of days to look back
            
        Returns:
            Sentiment data for the ticker
        """
        try:
            url = self._internal_url(f"ticker/{symbol}")
            params = {"lookback_hours": max(1, days * 24)}
            response = await self.client.get(url, params=params)
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get sentiment for {symbol}: {e}")
            # Return default neutral sentiment on error
            return {
                "ticker": symbol,
                "sentiment": "neutral",
                "confidence": 0.0,
                "bullish_score": 0.0,
                "bearish_score": 0.0,
                "neutral_score": 1.0,
                "article_count": 0,
                "cache_hit": False
            }
    
    async def get_sentiment_history(
        self, 
        symbol: str, 
        days: int = 30,
        period_type: str = "daily"
    ) -> List[Dict]:
        """
        Get historical sentiment data for a ticker.
        
        Args:
            symbol: Stock ticker symbol
            days: Number of days of history
            period_type: Aggregation period (hourly, daily, weekly)
            
        Returns:
            Historical sentiment data
        """
        try:
            url = self._internal_url(f"history/{symbol}")
            params = {"days": days, "period_type": period_type}
            response = await self.client.get(url, params=params)
            response.raise_for_status()
            return response.json().get("points", [])
        except httpx.HTTPError as e:
            logger.error(f"Failed to get sentiment history for {symbol}: {e}")
            return []
    
    async def analyze_text(self, text: str) -> Dict:
        """
        Analyze sentiment of custom text.
        
        Args:
            text: Text to analyze
            
        Returns:
            Sentiment analysis result
        """
        try:
            url = f"{self.base_url}/api/v1/sentiment/analyze-text"
            response = await self.client.post(url, json={"text": text})
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to analyze text sentiment: {e}")
            return {
                "sentiment": "neutral",
                "confidence": 0.0,
                "bullish_score": 0.0,
                "bearish_score": 0.0,
                "neutral_score": 1.0
            }
    
    async def get_top_movers(
        self, 
        threshold: float = 0.3,
        period: str = "24h",
        limit: int = 10
    ) -> List[Dict]:
        """
        Get tickers with significant sentiment changes.
        
        Args:
            threshold: Minimum change magnitude
            period: Time period (1h, 24h, 7d)
            limit: Number of results
            
        Returns:
            List of tickers with sentiment shifts
        """
        try:
            url = f"{self.base_url}/api/v1/sentiment/top-movers"
            params = {"threshold": threshold, "period": period, "limit": limit}
            response = await self.client.get(url, params=params)
            response.raise_for_status()
            return response.json().get("movers", [])
        except httpx.HTTPError as e:
            logger.error(f"Failed to get top movers: {e}")
            return []
    
    async def close(self):
        """Close the HTTP client."""
        await self.client.aclose()
