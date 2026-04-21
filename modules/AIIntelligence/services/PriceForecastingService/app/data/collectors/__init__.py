"""
Data collection components for the Price Forecasting Service.

This module provides collectors for various data sources:
1. Market data (OHLCV prices, volume, etc.)
2. Sentiment data (news, social media sentiment)
3. Fundamental data (financial statements, valuation metrics)
4. Alternative data (options, macroeconomic indicators)
"""

from typing import Dict, List, Optional, Any
import logging
from datetime import datetime, timedelta
import asyncio

logger = logging.getLogger(__name__)

__all__ = [
    "MarketDataCollector",
    "SentimentDataCollector", 
    "FundamentalDataCollector",
    "DataCollectorFactory",
]