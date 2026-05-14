"""Repository for recommendation settings."""

from typing import Any, Dict, Optional

from sqlalchemy import Select, desc, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models.recommendation_settings import RecommendationSettings
from app.db.repositories._uuid import normalize_uuid


class RecommendationSettingsRepository:
    """Data access layer for recommendation settings."""

    DEFAULTS: Dict[str, Any] = {
        "is_enabled": True,
        "scheduler_enabled": False,
        "scheduler_cron": "0 7 * * 1-5",
        "scheduler_timezone": "UTC",
        "universe_symbols_json": [],
        "forecast_horizon_days": 30,
        "sentiment_lookback_days": 7,
        "min_confidence_threshold": 0.65,
        "buy_upside_threshold_pct": 10.0,
        "sell_downside_threshold_pct": 10.0,
        "strong_buy_upside_threshold_pct": 15.0,
        "strong_sell_downside_threshold_pct": 15.0,
        "positive_forecast_threshold_pct": 2.0,
        "negative_forecast_threshold_pct": 2.0,
        "stop_loss_pct": 8.0,
        "take_profit_pct": 12.0,
        "recommendation_expiry_days": 30,
        "max_portfolio_weight_for_buy": 0.10,
        "allow_hold_recommendations": True,
    }

    def __init__(self, session: AsyncSession):
        self._session = session

    async def get_settings(self, tenant_id: Optional[str] = None) -> RecommendationSettings:
        normalized_tenant_id = normalize_uuid(tenant_id)
        stmt: Select = (
            select(RecommendationSettings)
            .where(RecommendationSettings.tenant_id == normalized_tenant_id)
            .order_by(desc(RecommendationSettings.updated_at))
            .limit(1)
        )
        result = await self._session.execute(stmt)
        settings_obj = result.scalar_one_or_none()
        if settings_obj is not None:
            return settings_obj

        settings_obj = RecommendationSettings(
            tenant_id=normalized_tenant_id,
            **self.DEFAULTS,
        )
        self._session.add(settings_obj)
        await self._session.commit()
        await self._session.refresh(settings_obj)
        return settings_obj

    async def upsert_settings(
        self, payload: Dict[str, Any], tenant_id: Optional[str] = None
    ) -> RecommendationSettings:
        settings_obj = await self.get_settings(tenant_id=tenant_id)
        for key, value in payload.items():
            if hasattr(settings_obj, key) and value is not None:
                setattr(settings_obj, key, value)
        await self._session.commit()
        await self._session.refresh(settings_obj)
        return settings_obj

    def to_dict(self, settings_obj: RecommendationSettings) -> Dict[str, Any]:
        return {
            "id": str(settings_obj.id),
            "tenant_id": str(settings_obj.tenant_id),
            "is_enabled": settings_obj.is_enabled,
            "scheduler_enabled": settings_obj.scheduler_enabled,
            "scheduler_cron": settings_obj.scheduler_cron,
            "scheduler_timezone": settings_obj.scheduler_timezone,
            "universe_symbols": settings_obj.universe_symbols_json or [],
            "forecast_horizon_days": settings_obj.forecast_horizon_days,
            "sentiment_lookback_days": settings_obj.sentiment_lookback_days,
            "min_confidence_threshold": settings_obj.min_confidence_threshold,
            "buy_upside_threshold_pct": settings_obj.buy_upside_threshold_pct,
            "sell_downside_threshold_pct": settings_obj.sell_downside_threshold_pct,
            "strong_buy_upside_threshold_pct": settings_obj.strong_buy_upside_threshold_pct,
            "strong_sell_downside_threshold_pct": settings_obj.strong_sell_downside_threshold_pct,
            "positive_forecast_threshold_pct": settings_obj.positive_forecast_threshold_pct,
            "negative_forecast_threshold_pct": settings_obj.negative_forecast_threshold_pct,
            "stop_loss_pct": settings_obj.stop_loss_pct,
            "take_profit_pct": settings_obj.take_profit_pct,
            "recommendation_expiry_days": settings_obj.recommendation_expiry_days,
            "max_portfolio_weight_for_buy": settings_obj.max_portfolio_weight_for_buy,
            "allow_hold_recommendations": settings_obj.allow_hold_recommendations,
            "created_at": settings_obj.created_at.isoformat() if settings_obj.created_at else None,
            "updated_at": settings_obj.updated_at.isoformat() if settings_obj.updated_at else None,
        }
