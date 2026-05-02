from datetime import date, datetime
from typing import List, Optional, Dict, Any
from sqlalchemy import select, desc
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import TickerFeature, PriceForecastResult

class FeatureStoreRepository:
    def __init__(self, session: AsyncSession):
        self.session = session

    async def get_latest_features(self, ticker: str, limit: int = 60) -> List[TickerFeature]:
        """Fetch latest features for a ticker ordered by date."""
        stmt = (
            select(TickerFeature)
            .where(TickerFeature.ticker == ticker.upper())
            .order_by(desc(TickerFeature.date))
            .limit(limit)
        )
        result = await self.session.execute(stmt)
        return list(result.scalars().all())

    async def save_forecast(
        self, 
        symbol: str, 
        generated_at: datetime, 
        horizon_days: int, 
        model_version: str, 
        current_price: float, 
        forecast_data: List[Dict[str, Any]],
        confidence_level: float = 0.95
    ) -> PriceForecastResult:
        """Persist a new forecast result."""
        result = PriceForecastResult(
            symbol=symbol.upper(),
            generated_at=generated_at,
            horizon_days=horizon_days,
            model_version=model_version,
            current_price=current_price,
            forecast_data=forecast_data,
            confidence_level=confidence_level
        )
        self.session.add(result)
        await self.session.commit()
        await self.session.refresh(result)
        return result

    async def get_latest_forecast(self, symbol: str) -> Optional[PriceForecastResult]:
        """Fetch the most recent forecast for a symbol."""
        stmt = (
            select(PriceForecastResult)
            .where(PriceForecastResult.symbol == symbol.upper())
            .order_by(desc(PriceForecastResult.generated_at))
            .limit(1)
        )
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()

    async def save_analysis_report(
        self,
        symbol: str,
        content: str,
        metadata_json: Optional[Dict[str, Any]] = None,
        forecast_id: Optional[int] = None
    ) -> Any:
        """Save an AI-generated analysis report."""
        from app.db.models import AnalysisReport
        report = AnalysisReport(
            symbol=symbol.upper(),
            generated_at=datetime.utcnow(),
            content=content,
            metadata_json=metadata_json,
            forecast_id=forecast_id
        )
        self.session.add(report)
        await self.session.commit()
        await self.session.refresh(report)
        return report

    async def get_latest_analysis_report(self, symbol: str) -> Optional[Any]:
        """Fetch the most recent analysis report for a symbol."""
        from app.db.models import AnalysisReport
        stmt = (
            select(AnalysisReport)
            .where(AnalysisReport.symbol == symbol.upper())
            .order_by(desc(AnalysisReport.generated_at))
            .limit(1)
        )
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()
