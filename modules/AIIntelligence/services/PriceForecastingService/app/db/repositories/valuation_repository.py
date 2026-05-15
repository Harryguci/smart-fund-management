"""Repository for working with fair value analysis results."""

from datetime import datetime, timedelta
from typing import List, Optional, Dict, Any
from sqlalchemy import Select, select, desc
from sqlalchemy.ext.asyncio import AsyncSession
import json

from app.db.models.fair_value_analysis import FairValueAnalysis
from app.db.repositories._uuid import normalize_uuid


class ValuationRepository:
    """Data access layer for fair value analysis results."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def save_valuation(
        self,
        tenant_id: Optional[str],
        symbol: str,
        dcf_value: Optional[float],
        pe_based_value: Optional[float],
        pb_based_value: Optional[float],
        final_target_price: float,
        current_price: float,
        upside_downside_pct: float,
        rating: str,
        method: str = "ensemble",
        confidence_score: float = 0.7,
        assumptions: Optional[Dict[str, Any]] = None
    ) -> FairValueAnalysis:
        """
        Persist a new fair value analysis.
        
        Args:
            tenant_id: Optional tenant ID for multi-tenancy
            symbol: Stock ticker symbol
            dcf_value: DCF valuation result
            pe_based_value: P/E based valuation
            pb_based_value: P/B based valuation
            final_target_price: Final target price
            current_price: Current market price
            upside_downside_pct: Upside/downside percentage
            rating: Valuation rating (Undervalued/Overvalued/Fair)
            method: Valuation method used
            confidence_score: Confidence score for the analysis
            assumptions: Assumptions used in valuation
            
        Returns:
            Saved FairValueAnalysis object
        """
        valuation = FairValueAnalysis(
            tenant_id=normalize_uuid(tenant_id),
            symbol=symbol.upper(),
            dcf_value=dcf_value,
            pe_based_value=pe_based_value,
            pb_based_value=pb_based_value,
            final_target_price=final_target_price,
            current_price=current_price,
            upside_downside_pct=upside_downside_pct,
            rating=rating,
            analysis_date=datetime.utcnow()
        )
        
        self._session.add(valuation)
        await self._session.commit()
        await self._session.refresh(valuation)
        
        return valuation

    async def get_latest_valuation(
        self, symbol: str, tenant_id: Optional[str] = None
    ) -> Optional[FairValueAnalysis]:
        """
        Get the most recent valuation for a symbol.
        
        Returns the latest valuation (by analysis_date) for the symbol.
        """
        stmt: Select = (
            select(FairValueAnalysis)
            .where(
                FairValueAnalysis.symbol == symbol.upper(),
                FairValueAnalysis.analysis_date >= datetime.utcnow() - timedelta(days=7)
            )
        )
        
        if tenant_id:
            stmt = stmt.where(FairValueAnalysis.tenant_id == str(normalize_uuid(tenant_id)))
        
        stmt = stmt.order_by(desc(FairValueAnalysis.analysis_date)).limit(1)
        
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none()

    async def get_valuation_history(
        self, symbol: str, limit: int = 10, tenant_id: Optional[str] = None
    ) -> List[FairValueAnalysis]:
        """
        Get historical valuations for a symbol.
        
        Returns the most recent valuations (by analysis_date).
        """
        stmt: Select = (
            select(FairValueAnalysis)
            .where(FairValueAnalysis.symbol == symbol.upper())
        )
        
        if tenant_id:
            stmt = stmt.where(FairValueAnalysis.tenant_id == str(normalize_uuid(tenant_id)))
        
        stmt = stmt.order_by(desc(FairValueAnalysis.analysis_date)).limit(limit)
        
        result = await self._session.execute(stmt)
        return list(result.scalars().all())

    def to_dict(self, valuation: FairValueAnalysis) -> Dict[str, Any]:
        """Convert FairValueAnalysis ORM object to dictionary."""
        return {
            'id': str(valuation.id),
            'symbol': valuation.symbol,
            'dcf_value': valuation.dcf_value,
            'pe_based_value': valuation.pe_based_value,
            'pb_based_value': valuation.pb_based_value,
            'final_target_price': valuation.final_target_price,
            'current_price': valuation.current_price,
            'upside_downside_pct': valuation.upside_downside_pct,
            'rating': valuation.rating,
            'analysis_date': valuation.analysis_date.isoformat(),
            'created_at': valuation.created_at.isoformat()
        }
