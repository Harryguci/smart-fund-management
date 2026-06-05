"""Repository for working with AI trade recommendation results."""

import json
from datetime import datetime, timedelta
from typing import List, Optional, Dict, Any
from sqlalchemy import Select, select, desc
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models.ai_recommendation import AIRecommendation
from app.db.repositories._uuid import normalize_uuid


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
        current_price: float,
        target_price: float,
        stop_loss_price: Optional[float],
        take_profit_price: Optional[float],
        reasoning_text: str,
        risk_factors: List[str],
        time_horizon: int,
        sentiment_score: Optional[float] = None,
        forecast_id: Optional[str] = None,
        valuation_id: Optional[str] = None,
        signal_analysis: Optional[Dict[str, Any]] = None,
        data_sources: Optional[Dict[str, Any]] = None,
        portfolio_weight: Optional[float] = None,
        run_id: Optional[str] = None,
        recommendation_scope: str = "SYMBOL",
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
            tenant_id=normalize_uuid(tenant_id),
            symbol=symbol.upper(),
            recommendation=recommendation,
            confidence_score=confidence_score,
            current_price=current_price,
            target_price=target_price,
            stop_loss_price=stop_loss_price,
            take_profit_price=take_profit_price,
            reasoning_text=reasoning_text,
            risk_factors_json=risk_factors,
            signal_analysis_json=signal_analysis,
            data_sources_json=data_sources,
            portfolio_weight=portfolio_weight,
            time_horizon_days=time_horizon,
            recommendation_scope=recommendation_scope,
            run_id=normalize_uuid(run_id, default=None) if run_id else None,
            sentiment_score=sentiment_score,
            # forecast_id/valuation_id are UUID in DB; cast/normalize to prevent asyncpg datatype mismatch
            forecast_id=normalize_uuid(forecast_id, default=None) if forecast_id else None,
            valuation_id=normalize_uuid(valuation_id, default=None) if valuation_id else None,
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
            stmt = stmt.where(AIRecommendation.tenant_id == normalize_uuid(tenant_id))
        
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
            stmt = stmt.where(AIRecommendation.tenant_id == normalize_uuid(tenant_id))
        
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
            stmt = stmt.where(AIRecommendation.tenant_id == normalize_uuid(tenant_id))
        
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

    def to_dict(
        self,
        recommendation: AIRecommendation,
        current_market_price: Optional[float] = None,
    ) -> Dict[str, Any]:
        """Convert AIRecommendation ORM object to dictionary."""
        outcome_status = recommendation.outcome_status or "OPEN"
        realized_return_pct = recommendation.realized_return_pct

        if current_market_price is not None and recommendation.current_price:
            outcome_status, realized_return_pct = self._evaluate_outcome(
                recommendation,
                current_market_price,
            )

        return {
            "id": str(recommendation.id),
            "run_id": str(recommendation.run_id) if recommendation.run_id else None,
            "symbol": recommendation.symbol,
            "recommendation": recommendation.recommendation,
            "confidence_score": recommendation.confidence_score,
            "current_price": recommendation.current_price,
            "current_market_price": current_market_price,
            "target_price": recommendation.target_price,
            "stop_loss_price": recommendation.stop_loss_price,
            "take_profit_price": recommendation.take_profit_price,
            "reasoning_text": recommendation.reasoning_text,
            "risk_factors": self._normalize_string_list(recommendation.risk_factors_json),
            "signal_analysis": self._normalize_object_dict(recommendation.signal_analysis_json),
            "data_sources": self._normalize_object_dict(recommendation.data_sources_json),
            "portfolio_weight": recommendation.portfolio_weight,
            "time_horizon_days": recommendation.time_horizon_days,
            "recommendation_scope": recommendation.recommendation_scope,
            "outcome_status": outcome_status,
            "realized_return_pct": realized_return_pct,
            "sentiment_score": recommendation.sentiment_score,
            "created_at": recommendation.created_at.isoformat(),
            "expires_at": recommendation.expires_at.isoformat() if recommendation.expires_at else None,
        }

    def _evaluate_outcome(
        self,
        recommendation: AIRecommendation,
        current_market_price: float,
    ) -> tuple[str, Optional[float]]:
        direction = recommendation.recommendation.upper()
        entry_price = recommendation.current_price
        if not entry_price:
            return recommendation.outcome_status or "OPEN", recommendation.realized_return_pct

        if direction in {"BUY", "STRONG BUY"}:
            realized_return_pct = ((current_market_price - entry_price) / entry_price) * 100
            if recommendation.stop_loss_price is not None and current_market_price <= recommendation.stop_loss_price:
                return "STOP_LOSS_HIT", round(realized_return_pct, 2)
            if recommendation.take_profit_price is not None and current_market_price >= recommendation.take_profit_price:
                return "TAKE_PROFIT_HIT", round(realized_return_pct, 2)
        elif direction in {"SELL", "STRONG SELL"}:
            realized_return_pct = ((entry_price - current_market_price) / entry_price) * 100
            if recommendation.stop_loss_price is not None and current_market_price >= recommendation.stop_loss_price:
                return "STOP_LOSS_HIT", round(realized_return_pct, 2)
            if recommendation.take_profit_price is not None and current_market_price <= recommendation.take_profit_price:
                return "TAKE_PROFIT_HIT", round(realized_return_pct, 2)
        else:
            realized_return_pct = ((current_market_price - entry_price) / entry_price) * 100

        if recommendation.expires_at and recommendation.expires_at < datetime.utcnow():
            return "EXPIRED", round(realized_return_pct, 2)

        return "OPEN", round(realized_return_pct, 2)

    @staticmethod
    def _normalize_string_list(value: Any) -> List[str]:
        if value is None:
            return []
        if isinstance(value, list):
            return [str(item) for item in value]
        if isinstance(value, tuple):
            return [str(item) for item in value]
        if isinstance(value, str):
            raw = value.strip()
            if not raw:
                return []
            try:
                parsed = json.loads(raw)
            except json.JSONDecodeError:
                return [raw]
            if isinstance(parsed, list):
                return [str(item) for item in parsed]
            return [str(parsed)]
        return [str(value)]

    @staticmethod
    def _normalize_object_dict(value: Any) -> Dict[str, Any]:
        if value is None:
            return {}
        if isinstance(value, dict):
            return value
        if isinstance(value, str):
            raw = value.strip()
            if not raw:
                return {}
            try:
                parsed = json.loads(raw)
            except json.JSONDecodeError:
                return {"raw": raw}
            return parsed if isinstance(parsed, dict) else {"raw": parsed}
        return {"raw": value}
