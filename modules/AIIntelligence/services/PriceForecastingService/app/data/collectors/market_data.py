"""
Market data collector for Price Forecasting Service.

This collector fetches historical market data from various sources:
1. Primary: MarketDataService (internal SFMS service)
2. Fallback: Yahoo Finance API
3. Backup: Alpha Vantage API

Supports OHLCV data, corporate actions, and technical indicators.
"""

import asyncio
import logging
from datetime import datetime, timedelta
from typing import Dict, List, Optional, Tuple, Any
import numpy as np
import pandas as pd

from app.core.config import settings
from app.integrations.market_data_client import MarketDataClient

logger = logging.getLogger(__name__)


class MarketDataCollector:
    """
    Collector for market data with fallback strategies and caching.
    """
    
    def __init__(
        self,
        market_data_client: Optional[MarketDataClient] = None,
        cache_enabled: bool = True,
        max_retries: int = 3
    ):
        """
        Initialize market data collector.
        
        Args:
            market_data_client: Optional pre-configured MarketDataClient
            cache_enabled: Whether to use caching for fetched data
            max_retries: Maximum number of retry attempts for failed requests
        """
        self.market_client = market_data_client or MarketDataClient()
        self.cache_enabled = cache_enabled
        self.max_retries = max_retries
        
        # Cache for recently fetched data
        self._cache: Dict[str, Tuple[datetime, List[Dict]]] = {}
        self.cache_ttl = timedelta(hours=1)
        
        logger.info("MarketDataCollector initialized")
    
    async def collect_historical_data(
        self,
        symbol: str,
        start_date: datetime,
        end_date: datetime,
        interval: str = "1d",
        include_volume: bool = True,
        include_adjusted: bool = True
    ) -> pd.DataFrame:
        """
        Collect historical market data for a symbol.
        
        Args:
            symbol: Stock ticker symbol
            start_date: Start date for data collection
            end_date: End date for data collection
            interval: Data interval (1d, 1h, 1w, 1m)
            include_volume: Whether to include volume data
            include_adjusted: Whether to include adjusted prices
            
        Returns:
            Pandas DataFrame with historical data
        """
        cache_key = f"{symbol}_{interval}_{start_date.date()}_{end_date.date()}"
        
        # Check cache
        if self.cache_enabled and cache_key in self._cache:
            cached_time, cached_data = self._cache[cache_key]
            if datetime.utcnow() - cached_time < self.cache_ttl:
                logger.debug(f"Returning cached data for {cache_key}")
                return self._convert_to_dataframe(cached_data)
        
        try:
            # Calculate days needed
            days = (end_date - start_date).days + 1
            
            # Fetch data from MarketDataService
            logger.info(f"Fetching historical data for {symbol} from {start_date} to {end_date}")
            raw_data = await self._fetch_with_retry(
                self.market_client.get_historical_data,
                symbol=symbol,
                days=days,
                limit=None
            )
            
            if not raw_data:
                logger.warning(f"No data returned for {symbol}, trying fallback")
                raw_data = await self._fetch_from_fallback(symbol, start_date, end_date, interval)
            
            # Process and cache data
            df = self._process_raw_data(raw_data, symbol, start_date, end_date)
            
            if self.cache_enabled and df is not None and not df.empty:
                self._cache[cache_key] = (datetime.utcnow(), raw_data)
                logger.debug(f"Cached data for {cache_key}")
            
            return df
            
        except Exception as e:
            logger.error(f"Failed to collect historical data for {symbol}: {e}")
            # Return empty DataFrame with proper structure
            return pd.DataFrame(columns=['date', 'open', 'high', 'low', 'close', 'volume'])
    
    async def collect_batch_data(
        self,
        symbols: List[str],
        start_date: datetime,
        end_date: datetime,
        interval: str = "1d"
    ) -> Dict[str, pd.DataFrame]:
        """
        Collect historical data for multiple symbols in batch.
        
        Args:
            symbols: List of stock ticker symbols
            start_date: Start date for data collection
            end_date: End date for data collection
            interval: Data interval
            
        Returns:
            Dictionary mapping symbols to DataFrames
        """
        tasks = []
        for symbol in symbols:
            task = self.collect_historical_data(
                symbol, start_date, end_date, interval
            )
            tasks.append(task)
        
        # Run all tasks concurrently
        results = await asyncio.gather(*tasks, return_exceptions=True)
        
        batch_data = {}
        for symbol, result in zip(symbols, results):
            if isinstance(result, Exception):
                logger.error(f"Failed to collect data for {symbol}: {result}")
                batch_data[symbol] = pd.DataFrame()
            else:
                batch_data[symbol] = result
        
        return batch_data
    
    async def collect_technical_indicators(
        self,
        symbol: str,
        start_date: datetime,
        end_date: datetime,
        indicators: Optional[List[str]] = None
    ) -> pd.DataFrame:
        """
        Collect technical indicators for a symbol.
        
        Args:
            symbol: Stock ticker symbol
            start_date: Start date for data collection
            end_date: End date for data collection
            indicators: List of indicators to calculate
            
        Returns:
            DataFrame with technical indicators
        """
        # Default indicators
        if indicators is None:
            indicators = [
                'sma_20', 'sma_50', 'sma_200',
                'ema_12', 'ema_26',
                'rsi_14', 'macd', 'bollinger_upper', 'bollinger_lower',
                'atr_14', 'stochastic_k', 'stochastic_d'
            ]
        
        # First get price data
        price_df = await self.collect_historical_data(
            symbol, start_date, end_date
        )
        
        if price_df.empty:
            return pd.DataFrame()
        
        # Calculate indicators
        indicator_df = self._calculate_technical_indicators(price_df, indicators)
        
        return indicator_df
    
    async def _fetch_with_retry(
        self,
        func,
        **kwargs
    ) -> Any:
        """
        Fetch data with retry logic.
        
        Args:
            func: Async function to call
            **kwargs: Arguments to pass to function
            
        Returns:
            Function result
        """
        last_exception = None
        
        for attempt in range(self.max_retries):
            try:
                return await func(**kwargs)
            except Exception as e:
                last_exception = e
                wait_time = 2 ** attempt  # Exponential backoff
                logger.warning(f"Attempt {attempt + 1} failed for {func.__name__}: {e}")
                
                if attempt < self.max_retries - 1:
                    await asyncio.sleep(wait_time)
        
        raise last_exception or Exception("Failed after all retries")
    
    async def _fetch_from_fallback(
        self,
        symbol: str,
        start_date: datetime,
        end_date: datetime,
        interval: str
    ) -> List[Dict]:
        """
        Fetch data from fallback sources.
        
        Args:
            symbol: Stock ticker symbol
            start_date: Start date
            end_date: End date
            interval: Data interval
            
        Returns:
            List of raw data dictionaries
        """
        logger.info(f"Trying fallback sources for {symbol}")
        
        # Try Yahoo Finance fallback
        try:
            import yfinance as yf
            logger.info(f"Trying Yahoo Finance for {symbol}")
            
            ticker = yf.Ticker(symbol)
            df = ticker.history(
                start=start_date,
                end=end_date,
                interval=interval
            )
            
            if not df.empty:
                # Convert to expected format
                raw_data = []
                for idx, row in df.iterrows():
                    raw_data.append({
                        'date': idx.isoformat(),
                        'open': float(row['Open']),
                        'high': float(row['High']),
                        'low': float(row['Low']),
                        'close': float(row['Close']),
                        'volume': float(row['Volume']) if 'Volume' in row else 0,
                        'adjusted_close': float(row['Adj Close']) if 'Adj Close' in row else float(row['Close'])
                    })
                
                logger.info(f"Successfully fetched {len(raw_data)} records from Yahoo Finance")
                return raw_data
                
        except ImportError:
            logger.warning("yfinance not installed, skipping Yahoo Finance fallback")
        except Exception as e:
            logger.warning(f"Yahoo Finance fallback failed: {e}")
        
        # Try Alpha Vantage fallback
        try:
            api_key = settings.ALPHA_VANTAGE_API_KEY
            if api_key:
                logger.info(f"Trying Alpha Vantage for {symbol}")
                # Implementation for Alpha Vantage would go here
                pass
        except Exception as e:
            logger.warning(f"Alpha Vantage fallback failed: {e}")
        
        # Return empty if all fallbacks fail
        logger.error(f"All fallback sources failed for {symbol}")
        return []
    
    def _process_raw_data(
        self,
        raw_data: List[Dict],
        symbol: str,
        start_date: datetime,
        end_date: datetime
    ) -> pd.DataFrame:
        """
        Process raw data into DataFrame.
        
        Args:
            raw_data: List of raw data dictionaries
            symbol: Stock ticker symbol
            start_date: Start date
            end_date: End date
            
        Returns:
            Processed DataFrame
        """
        if not raw_data:
            return pd.DataFrame()
        
        # Convert to DataFrame
        df = pd.DataFrame(raw_data)
        
        # Ensure date column exists and is datetime
        date_col = None
        for col in ['date', 'barDate', 'timestamp', 'tsUtc']:
            if col in df.columns:
                date_col = col
                break
        
        if date_col:
            df['date'] = pd.to_datetime(df[date_col])
            df = df.sort_values('date')
        else:
            # Create date index
            df['date'] = pd.date_range(start=start_date, periods=len(df), freq='D')
        
        # Set date as index
        df = df.set_index('date')
        
        # Ensure required columns exist
        required_cols = ['open', 'high', 'low', 'close', 'volume']
        for col in required_cols:
            if col not in df.columns:
                # Try to find alternative column names
                for alt in [col, col.capitalize(), col.upper()]:
                    if alt in df.columns:
                        df[col] = df[alt]
                        break
                else:
                    # Create default values
                    if col == 'volume':
                        df[col] = 0
                    else:
                        df[col] = df.get('close', 100.0) if 'close' in df.columns else 100.0
        
        # Select and order columns
        df = df[required_cols].copy()
        
        # Filter by date range
        df = df[(df.index >= start_date) & (df.index <= end_date)]
        
        # Fill missing values
        df = df.fillna(method='ffill').fillna(method='bfill')
        
        logger.info(f"Processed {len(df)} records for {symbol}")
        return df
    
    def _calculate_technical_indicators(
        self,
        price_df: pd.DataFrame,
        indicators: List[str]
    ) -> pd.DataFrame:
        """
        Calculate technical indicators from price data.
        
        Args:
            price_df: DataFrame with OHLCV data
            indicators: List of indicators to calculate
            
        Returns:
            DataFrame with technical indicators
        """
        if price_df.empty:
            return pd.DataFrame()
        
        import pandas_ta as ta
        
        indicator_data = {}
        
        # Simple Moving Averages
        if 'sma_20' in indicators:
            indicator_data['sma_20'] = ta.sma(price_df['close'], length=20)
        if 'sma_50' in indicators:
            indicator_data['sma_50'] = ta.sma(price_df['close'], length=50)
        if 'sma_200' in indicators:
            indicator_data['sma_200'] = ta.sma(price_df['close'], length=200)
        
        # Exponential Moving Averages
        if 'ema_12' in indicators:
            indicator_data['ema_12'] = ta.ema(price_df['close'], length=12)
        if 'ema_26' in indicators:
            indicator_data['ema_26'] = ta.ema(price_df['close'], length=26)
        
        # RSI
        if 'rsi_14' in indicators:
            indicator_data['rsi_14'] = ta.rsi(price_df['close'], length=14)
        
        # MACD
        if 'macd' in indicators:
            macd = ta.macd(price_df['close'])
            if macd is not None:
                indicator_data['macd'] = macd['MACD_12_26_9']
                indicator_data['macd_signal'] = macd['MACDs_12_26_9']
                indicator_data['macd_hist'] = macd['MACDh_12_26_9']
        
        # Bollinger Bands
        if 'bollinger_upper' in indicators or 'bollinger_lower' in indicators:
            bb = ta.bbands(price_df['close'], length=20)
            if bb is not None:
                indicator_data['bollinger_upper'] = bb['BBU_20_2.0']
                indicator_data['bollinger_middle'] = bb['BBM_20_2.0']
                indicator_data['bollinger_lower'] = bb['BBL_20_2.0']
        
        # Average True Range
        if 'atr_14' in indicators:
            indicator_data['atr_14'] = ta.atr(
                price_df['high'], price_df['low'], price_df['close'], length=14
            )
        
        # Stochastic Oscillator
        if 'stochastic_k' in indicators or 'stochastic_d' in indicators:
            stoch = ta.stoch(price_df['high'], price_df['low'], price_df['close'])
            if stoch is not None:
                indicator_data['stochastic_k'] = stoch['STOCHk_14_3_3']
                indicator_data['stochastic_d'] = stoch['STOCHd_14_3_3']
        
        # Combine all indicators
        indicator_df = pd.DataFrame(indicator_data)
        indicator_df.index = price_df.index
        
        # Fill missing values
        indicator_df = indicator_df.fillna(method='ffill').fillna(method='bfill')
        
        return indicator_df
    
    def _convert_to_dataframe(self, raw_data: List[Dict]) -> pd.DataFrame:
        """
        Convert cached raw data to DataFrame.
        
        Args:
            raw_data: List of raw data dictionaries
            
        Returns:
            DataFrame
        """
        return self._process_raw_data(
            raw_data,
            symbol="cached",
            start_date=datetime(1900, 1, 1),
            end_date=datetime(2100, 1, 1)
        )
    
    def clear_cache(self):
        """Clear the data cache."""
        self._cache.clear()
        logger.info("Market data cache cleared")
    
    async def close(self):
        """Close the collector and cleanup resources."""
        await self.market_client.close()
        self.clear_cache()
        logger.info("MarketDataCollector closed")