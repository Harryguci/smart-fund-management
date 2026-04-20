"""Repository for working with AI trade recommendation results."""

from datetime import datetime, timedelta
from typing import List, Optional, Dict, Any
from sqlalchemy import Select, select, desc, and_
from sqlalchemy.ext.asyncio import AsyncSession
import json

from app.db.models.ai_recommendation import AIRecommendation


class RecommendationRepository:
    """Data access layer for AI recommendation results."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def save_recommendation(
        self,
        tenant_id: Optional[str],
        symbol: str,
        recommendation: str,
        confidence_score: float,
        target_price: float,
        stop_loss_price: Optional[float],
        reasoning_text: str,
        risk_factors: List[str],
        time_horizon: int,
        sentiment_score: Optional[float] = None,
        forecast_id: Optional[str] = None,
        valuation_id: Optional[str] = None
    ) -> AIRecommendation:
        """
        Persist a new AI recommendation.
        
        Args:
            tenant_id: Optional tenant ID for multi-tenancy
            symbol: Stock ticker symbol
            recommendation: Recommendation (BUY/SELL/HOLD)
            confidence_score: Confidence score (0.0-1.0)
            target_price: Target price
            stop_loss_price: Optional stop loss price
            reasoning_text: Reasoning for the recommendation
            risk_factors: List of risk factors
            time_horizon: Time horizon in days
            sentiment_score: Optional sentiment score
            forecast_id: Optional associated forecast ID
            valuation_id: Optional associated valuation ID
            
        Returns:
            Saved AIRecommendation object
        """
        # Set expiration date based on time horizon
        expires_at = datetime.utcnow() + timedelta(days=time_horizon)
        
        recommendation_obj = AIRecommendation(
            tenant_id=tenant_id or str(tenant_id),
            symbol=symbol.upper(),
            recommendation=recommendation,
            confidence_score=confidence_score,
            target_price=target_price,
            stop_loss_price=stop_loss_price,
            reasoning_text=reasoning_text,
            sentiment_score=sentiment_score,
            forecast_id=forecast_id,
            valuation_id=valuation_id,
            expires_at=expires_at
        )
        
        self._session.add(recommendation_obj)
        await self._session.commit()
        await self._session.refresh(recommendation_obj)
        
        return recommendation_obj

    async def get_latest_recommendation(
        self, symbol: str, tenant_id: Optional[str] = None
    ) -> Optional[AIRecommendation]:
        """
        Get the most recent recommendation for a symbol.
        
        Returns the latest recommendation (by created_at) that hasn't expired.
        """
        stmt: Select = (
            select(AIRecommendation)
            .where(
                AIRecommendation.symbol == symbol.upper(),
                AIRecommendation.created_at >= datetime.utcnow() - timedelta(days=7),
                AIRecommendation.expires_at >= datetime.utcnow()
            )
        )
        
        if tenant_id:
            stmt = stmt.where(AIRecommendation.tenant_id == tenant_id)
        
        stmt = stmt.order_by(desc(AIRecommendation.created_at)).limit(1)
        
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none()

    async def get_recommendation_history(
        self, symbol: str, limit: int = 10, tenant_id: Optional[str] = None
    ) -> List[AIRecommendation]:
        """
        Get historical recommendations for a symbol.
        
        Returns the most recent recommendations (by created_at).
        """
        stmt: Select = (
            select(AIRecommendation)
            .where(AIRecommendation.symbol == symbol.upper())
        )
        
        if tenant_id:
            stmt = stmt.where(AIRecommendation.tenant_id == tenant_id)
        
        stmt = stmt.order_by(desc(AIRecommendation.created_at)).limit(limit)
        
        result = await self._session.execute(stmt)
        return list(result.scalars().all())

    async def get_active_recommendations(
        self, symbols: Optional[List[str]] = None, tenant_id: Optional[str] = None
    ) -> List[AIRecommendation]:
        """
        Get all active (non-expired) recommendations.
        
        Args:
            symbols: Optional list of symbols to filter by
            tenant_id: Optional tenant ID
            
        Returns:
            List of active recommendations
        """
        stmt: Select = (
            select(AIRecommendation)
            .where(AIRecommendation.expires_at >= datetime.utcnow())
        )
        
        if symbols:
            stmt = stmt.where(AIRecommendation.symbol.in_([s.upper() for s in symbols]))
        
        if tenant_id:
            stmt = stmt.where(AIRecommendation.tenant_id == tenant_id)
        
        stmt = stmt.order_by(desc(AIRecommendation.created_at))
        
        result = await self._session.execute(stmt)
        return list(result.scalars().all())

    async def get_batch_recommendations(
        self, symbols: List[str], tenant_id: Optional[str] = None
    ) -> List[AIRecommendation]:
        """
        Get latest recommendations for multiple symbols.
        
        Returns the latest non-expired recommendation for each symbol.
        """
        # This is a more complex query to get the latest per symbol
        # For simplicity, we'll query each symbol individually
        recommendations = []
        
        for symbol in symbols:
            recommendation = await self.get_latest_recommendation(symbol, tenant_id)
            if recommendation:
                recommendations.append(recommendation)
        
        return recommendations

    def to_dict(self, recommendation: AIRecommendation) -> Dict[str, Any]:
        """Convert AIRecommendation ORM object to dictionary."""
        return {
            'id': str(recommendation.id),
            'symbol': recommendation.symbol,
            'recommendation': recommendation.recommendation,
            'confidence_score': recommendation.confidence_score,
            'target_price': recommendation.target_price,
            'stop_loss_price': recommendation.stop_loss_price,
            'reasoning_text': recommendation.reasoning_text,
            'sentiment_score': recommendation.sentiment_score,
            'created_at': recommendation.created_at.isoformat(),
            'expires_at': recommendation.expires_at.isoformat() if recommendation.expires_at else None
        }