"""Repository for accessing the ETL Feature Store."""

from datetime import datetime, date
from typing import List, Optional, Dict, Any
from sqlalchemy import text
from sqlalchemy.ext.asyncio import AsyncSession
import numpy as np

class FeatureStoreRepository:
    """Data access layer for the ETL Feature Store (PostgreSQL)."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def get_ticker_features(
        self, 
        ticker: str, 
        start_date: Optional[date] = None, 
        end_date: Optional[date] = None,
        limit: int = 100
    ) -> List[Dict[str, Any]]:
        """
        Fetch historical features for a specific ticker.
        
        Args:
            ticker: Stock symbol
            start_date: Optional start date
            end_date: Optional end date
            limit: Maximum number of records to return
            
        Returns:
            List of feature dictionaries
        """
        query = """
            SELECT 
                ticker, 
                date, 
                rsi14, 
                macd, 
                macd_signal, 
                macd_hist, 
                sentiment_score, 
                sentiment_count, 
                embedding
            FROM ticker_features
            WHERE ticker = :ticker
        """
        
        params = {"ticker": ticker}
        
        if start_date:
            query += " AND date >= :start_date"
            params["start_date"] = start_date
            
        if end_date:
            query += " AND date <= :end_date"
            params["end_date"] = end_date
            
        query += " ORDER BY date DESC LIMIT :limit"
        params["limit"] = limit
        
        result = await self._session.execute(text(query), params)
        rows = result.mappings().all()
        
        # Reverse to get chronological order
        return list(reversed([dict(row) for row in rows]))

    async def get_latest_features(self, ticker: str) -> Optional[Dict[str, Any]]:
        """Get the most recent feature record for a ticker."""
        features = await self.get_ticker_features(ticker, limit=1)
        return features[0] if features else None
