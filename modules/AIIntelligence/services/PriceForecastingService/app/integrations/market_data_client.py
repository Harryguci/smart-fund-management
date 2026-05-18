import httpx
from typing import Optional, Dict, List
from datetime import datetime, timedelta
import logging

from app.core.config import settings

logger = logging.getLogger(__name__)


class MarketDataClient:
    """
    Client for integrating with MarketDataService.
    
    This client fetches real-time and historical market data needed for
    price forecasting and technical analysis.
    """
    
    def __init__(self, base_url: Optional[str] = None):
        self.base_url = base_url or settings.MARKET_DATA_SERVICE_URL
        self.client = httpx.AsyncClient(timeout=30.0)

    def _internal_url(self, path: str) -> str:
        base = (self.base_url or "").rstrip("/")
        return f"{base}/api/internal/v1/{path.lstrip('/')}"
    
    async def get_latest_quote(self, symbol: str) -> Dict:
        """
        Get the latest quote for a symbol.
        
        Args:
            symbol: Stock ticker symbol
            
        Returns:
            Latest quote data
        """
        try:
            url = self._internal_url(f"quotes/{symbol}")
            response = await self.client.get(url)
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get latest quote for {symbol}: {e}")
            raise
    
    async def get_batch_quotes(self, symbols: List[str]) -> Dict:
        """
        Get quotes for multiple symbols.
        
        Args:
            symbols: List of stock ticker symbols
            
        Returns:
            Batch quote data
        """
        try:
            url = self._internal_url("quotes")
            params = {"symbols": ",".join(symbols)}
            response = await self.client.get(url, params=params)
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get batch quotes: {e}")
            raise
    
    async def get_historical_data(
        self, 
        symbol: str, 
        days: int = 365,
        limit: Optional[int] = None
    ) -> List[Dict]:
        """
        Get historical price data for a symbol.
        
        Args:
            symbol: Stock ticker symbol
            days: Number of days of history to fetch
            limit: Optional limit on number of records
            
        Returns:
            Historical price data
        """
        try:
            url = self._internal_url(f"history/{symbol}")
            params = {
                "from": (datetime.utcnow() - timedelta(days=days)).isoformat(),
                "to": datetime.utcnow().isoformat()
            }
            if limit:
                params["limit"] = limit
            
            response = await self.client.get(url, params=params)
            response.raise_for_status()
            payload = response.json()
            return payload.get("points", payload.get("history", []))
        except httpx.HTTPError as e:
            logger.error(f"Failed to get historical data for {symbol}: {e}")
            raise
    
    async def get_symbols(self) -> List[Dict]:
        """
        Get list of available symbols.
        
        Returns:
            List of available symbols
        """
        try:
            url = f"{self.base_url}/api/v1/symbols"
            response = await self.client.get(url)
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get symbols: {e}")
            raise
    
    async def close(self):
        """Close the HTTP client."""
        await self.client.aclose()
