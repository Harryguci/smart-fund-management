import logging
from datetime import date, datetime
from typing import Optional, Dict, Any
from sqlalchemy import select, update
from sqlalchemy.ext.asyncio import AsyncSession
from app.models.ticker_feature import TickerFeature

logger = logging.getLogger(__name__)

class FeatureStoreRepository:
    def __init__(self, session: AsyncSession):
        self.session = session

    async def update_sentiment_score(self, ticker: str, feature_date: date, sentiment_score: float):
        """Update or create a ticker feature with the calculated sentiment score."""
        ticker = ticker.upper()
        
        # Check if record exists
        stmt = select(TickerFeature).where(
            TickerFeature.ticker == ticker,
            TickerFeature.date == feature_date
        )
        result = await self.session.execute(stmt)
        feature = result.scalar_one_or_none()

        if feature:
            # Update existing
            feature.sentiment_score = sentiment_score
            feature.processed_at = datetime.utcnow()
        else:
            # Create new (though usually ETL should have created it)
            feature = TickerFeature(
                ticker=ticker,
                date=feature_date,
                sentiment_score=sentiment_score,
                processed_at=datetime.utcnow()
            )
            self.session.add(feature)
        
        await self.session.commit()
        logger.info(f"Updated sentiment score for {ticker} on {feature_date} to {sentiment_score:.4f}")
