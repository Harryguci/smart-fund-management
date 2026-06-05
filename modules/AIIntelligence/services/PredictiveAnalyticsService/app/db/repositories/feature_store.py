from datetime import date, datetime, time, timedelta
from typing import List, Optional, Dict, Any
from sqlalchemy import select, desc
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import TickerFeature, PriceForecastResult, AnalysisReport, AnalysisSchedulerSettings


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
        confidence_level: float = 0.95,
        forecast_tier: Optional[str] = None,
    ) -> PriceForecastResult:
        """Persist a new forecast result."""
        result = PriceForecastResult(
            symbol=symbol.upper(),
            generated_at=generated_at,
            horizon_days=horizon_days,
            forecast_tier=forecast_tier,
            model_version=model_version,
            current_price=current_price,
            forecast_data=forecast_data,
            confidence_level=confidence_level,
        )
        self.session.add(result)
        await self.session.commit()
        await self.session.refresh(result)
        return result

    async def get_latest_forecast(
        self,
        symbol: str,
        *,
        forecast_tier: Optional[str] = None,
        horizon_days: Optional[int] = None,
    ) -> Optional[PriceForecastResult]:
        """Fetch the most recent forecast for a symbol, optionally filtered by tier."""
        stmt = select(PriceForecastResult).where(
            PriceForecastResult.symbol == symbol.upper()
        )
        if forecast_tier:
            stmt = stmt.where(PriceForecastResult.forecast_tier == forecast_tier)
        elif horizon_days is not None:
            stmt = stmt.where(PriceForecastResult.horizon_days == horizon_days)
        stmt = stmt.order_by(desc(PriceForecastResult.generated_at)).limit(1)
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()

    async def get_latest_forecasts_by_tier(
        self, symbol: str
    ) -> Dict[str, PriceForecastResult]:
        """Latest forecast per tier (short/medium/long) for a symbol."""
        out: Dict[str, PriceForecastResult] = {}
        for tier in ("short", "medium", "long"):
            row = await self.get_latest_forecast(symbol, forecast_tier=tier)
            if row:
                out[tier] = row
        return out

    # ──────────────────────────────────────
    #  Analysis Reports
    # ──────────────────────────────────────

    async def save_analysis_report(
        self,
        symbol: str,
        content: str,
        metadata_json: Optional[Dict[str, Any]] = None,
        forecast_id: Optional[int] = None,
        file_path: Optional[str] = None,
        status: str = "completed",
        error_message: Optional[str] = None
    ) -> AnalysisReport:
        """Save an AI-generated analysis report."""
        report = AnalysisReport(
            symbol=symbol.upper(),
            generated_at=datetime.utcnow(),
            content=content,
            metadata_json=metadata_json,
            forecast_id=forecast_id,
            file_path=file_path,
            status=status,
            error_message=error_message
        )
        self.session.add(report)
        await self.session.commit()
        await self.session.refresh(report)
        return report

    async def get_latest_analysis_report(self, symbol: str) -> Optional[AnalysisReport]:
        """Fetch the most recent completed analysis report for a symbol."""
        stmt = (
            select(AnalysisReport)
            .where(AnalysisReport.symbol == symbol.upper())
            .where(AnalysisReport.status == "completed")
            .order_by(desc(AnalysisReport.generated_at))
            .limit(1)
        )
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()

    async def get_completed_analysis_report_for_date(
        self,
        symbol: str,
        report_date: date,
    ) -> Optional[AnalysisReport]:
        """Fetch the latest completed analysis report for a symbol on a given UTC date."""
        day_start = datetime.combine(report_date, time.min)
        day_end = day_start + timedelta(days=1)

        stmt = (
            select(AnalysisReport)
            .where(AnalysisReport.symbol == symbol.upper())
            .where(AnalysisReport.status == "completed")
            .where(AnalysisReport.generated_at >= day_start)
            .where(AnalysisReport.generated_at < day_end)
            .order_by(desc(AnalysisReport.generated_at))
            .limit(1)
        )
        result = await self.session.execute(stmt)
        return result.scalar_one_or_none()

    async def list_analysis_reports(
        self,
        symbol: Optional[str] = None,
        status: Optional[str] = None,
        limit: int = 100
    ) -> List[AnalysisReport]:
        """List analysis reports with optional filters."""
        stmt = select(AnalysisReport)
        if symbol:
            stmt = stmt.where(AnalysisReport.symbol == symbol.upper())
        if status:
            stmt = stmt.where(AnalysisReport.status == status)
        stmt = stmt.order_by(desc(AnalysisReport.generated_at)).limit(limit)
        result = await self.session.execute(stmt)
        return list(result.scalars().all())

    async def get_all_reports_summary(self) -> List[Dict[str, Any]]:
        """Get a summary of the latest report per symbol."""
        from sqlalchemy import func, text

        subq = (
            select(
                AnalysisReport.symbol,
                func.max(AnalysisReport.generated_at).label("latest_ts")
            )
            .group_by(AnalysisReport.symbol)
            .subquery()
        )

        stmt = (
            select(AnalysisReport)
            .join(
                subq,
                (AnalysisReport.symbol == subq.c.symbol) &
                (AnalysisReport.generated_at == subq.c.latest_ts)
            )
            .order_by(AnalysisReport.symbol)
        )
        result = await self.session.execute(stmt)
        reports = result.scalars().all()

        summary = []
        for r in reports:
            summary.append({
                "symbol": r.symbol,
                "generated_at": r.generated_at,
                "status": r.status,
                "has_file": r.file_path is not None,
                "report_id": r.id
            })
        return summary

    # ──────────────────────────────────────
    #  Scheduler Settings
    # ──────────────────────────────────────

    async def get_scheduler_settings(self) -> AnalysisSchedulerSettings:
        """Get the scheduler settings singleton (create if not exists)."""
        stmt = select(AnalysisSchedulerSettings).limit(1)
        result = await self.session.execute(stmt)
        settings = result.scalar_one_or_none()
        if not settings:
            settings = AnalysisSchedulerSettings(
                enabled=True,
                cron_expression="0 6 * * 1-5",
                symbol_filter=["*"],
                updated_at=datetime.utcnow()
            )
            self.session.add(settings)
            await self.session.commit()
            await self.session.refresh(settings)
        return settings

    async def update_scheduler_settings(
        self,
        enabled: Optional[bool] = None,
        cron_expression: Optional[str] = None,
        symbol_filter: Optional[List[str]] = None
    ) -> AnalysisSchedulerSettings:
        """Update scheduler settings."""
        settings = await self.get_scheduler_settings()
        if enabled is not None:
            settings.enabled = enabled
        if cron_expression is not None:
            settings.cron_expression = cron_expression
        if symbol_filter is not None:
            settings.symbol_filter = symbol_filter
        settings.updated_at = datetime.utcnow()
        await self.session.commit()
        await self.session.refresh(settings)
        return settings

    async def update_scheduler_last_run(self) -> None:
        """Update the last_run_at timestamp to now."""
        settings = await self.get_scheduler_settings()
        settings.last_run_at = datetime.utcnow()
        settings.updated_at = datetime.utcnow()
        await self.session.commit()
