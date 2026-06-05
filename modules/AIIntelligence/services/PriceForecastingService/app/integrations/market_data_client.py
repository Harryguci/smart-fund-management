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

    def _service_host_base(self) -> str:
        base = (self.base_url or "").rstrip("/")
        if base.endswith("/api/v1"):
            return base[: -len("/api/v1")]
        return base

    def _internal_url(self, path: str) -> str:
        host = self._service_host_base()
        return f"{host}/api/internal/v1/{path.lstrip('/')}"

    def _public_api_url(self, path: str) -> str:
        host = self._service_host_base()
        return f"{host}/api/v1/{path.lstrip('/')}"
    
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
    
    async def get_eod_bars(
        self,
        symbol: str,
        *,
        days: int = 365,
        limit: Optional[int] = None,
    ) -> List[Dict]:
        """
        Fetch EOD OHLCV bars from MarketDataService internal endpoint.

        Uses the same eod_bars table as the frontend chart (GET /api/v1/eod/bars).
        """
        try:
            url = self._internal_url(f"eod/bars/{symbol}")
            params: dict[str, str] = {
                "from": (datetime.utcnow() - timedelta(days=days)).date().isoformat(),
                "to": datetime.utcnow().date().isoformat(),
            }
            if limit:
                params["limit"] = str(limit)

            response = await self.client.get(url, params=params)
            response.raise_for_status()
            payload = response.json()
            bars = payload.get("bars", [])
            if isinstance(bars, list) and bars:
                logger.info("Fetched %d EOD bars for %s", len(bars), symbol)
                return bars

            logger.warning("No EOD bars for %s, falling back to quote history", symbol)
            return await self.get_historical_data(symbol, days=days, limit=limit)
        except httpx.HTTPError as e:
            logger.warning(
                "EOD bars fetch failed for %s (%s), falling back to quote history",
                symbol,
                e,
            )
            return await self.get_historical_data(symbol, days=days, limit=limit)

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
            url = self._internal_url("symbols")
            response = await self.client.get(url)
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get symbols: {e}")
            raise
    
    async def close(self):
        """Close the HTTP client."""
        await self.client.aclose()
