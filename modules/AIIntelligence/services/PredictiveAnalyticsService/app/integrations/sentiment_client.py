import logging
import httpx
from typing import Optional, Dict, Any, List
from app.core.config import settings

logger = logging.getLogger(__name__)

class SentimentClient:
    def __init__(self):
        self.base_url = settings.SENTIMENT_ANALYSIS_SERVICE_URL.rstrip("/")

    async def get_ticker_sentiment(self, ticker: str) -> Optional[Dict[str, Any]]:
        """Get aggregated sentiment for a ticker (service-to-service, no JWT)."""
        url = f"{self.base_url}/internal/sentiment/ticker/{ticker}"
        try:
            async with httpx.AsyncClient() as client:
                response = await client.get(url, timeout=10.0)
                if response.status_code == 200:
                    return response.json()
                logger.warning(f"Failed to fetch sentiment for {ticker}: {response.status_code}")
        except Exception as e:
            logger.error(f"Error calling SentimentService for {ticker}: {e}")
        return None

    async def get_ticker_news(self, ticker: str, limit: int = 5) -> List[Dict[str, Any]]:
        """Get recent news with sentiment for a ticker (service-to-service, no JWT)."""
        url = f"{self.base_url}/sentiment/public/news/{ticker}"
        try:
            async with httpx.AsyncClient() as client:
                params = {"limit": limit}
                response = await client.get(url, params=params, timeout=10.0)
                if response.status_code == 200:
                    return response.json()
                logger.warning(f"Failed to fetch news for {ticker}: {response.status_code}")
        except Exception as e:
            logger.error(f"Error calling SentimentService news for {ticker}: {e}")
        return []

sentiment_client = SentimentClient()
