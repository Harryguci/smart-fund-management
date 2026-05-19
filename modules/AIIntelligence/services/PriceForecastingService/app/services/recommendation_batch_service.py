"""Shared batch execution service for recommendation generation."""

from __future__ import annotations

import logging
from datetime import datetime, timezone
from typing import Any, Dict, List, Optional
from zoneinfo import ZoneInfo, ZoneInfoNotFoundError

from sqlalchemy import Select, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.core.config import settings
from app.db.models.recommendation_settings import RecommendationSettings
from app.db.repositories.recommendation_repository import RecommendationRepository
from app.db.repositories.recommendation_run_repository import RecommendationRunRepository
from app.db.repositories.recommendation_settings_repository import RecommendationSettingsRepository
from app.integrations.market_data_client import MarketDataClient
from app.integrations.rag_client import RAGClient
from app.integrations.sentiment_client import SentimentClient
from app.ml.ensemble_forecaster import EnsembleForecaster
from app.services.forecast_service import ForecastService
from app.integrations.rabbitmq import publish_recommendation_run_completed
from app.services.recommendation_service import RecommendationService
from app.services.valuation_service import ValuationService

logger = logging.getLogger(__name__)

_ensemble_forecaster: Optional[EnsembleForecaster] = None


def get_ensemble_forecaster() -> EnsembleForecaster:
    """Singleton factory usable outside FastAPI app wiring."""
    global _ensemble_forecaster
    if _ensemble_forecaster is None:
        _ensemble_forecaster = EnsembleForecaster(device=settings.DEVICE)
        _ensemble_forecaster.initialize_models()
    return _ensemble_forecaster


def _build_recommendation_service() -> RecommendationService:
    market_client = MarketDataClient()
    rag_client = RAGClient()
    sentiment_client = SentimentClient()
    forecast_service = ForecastService(forecaster=get_ensemble_forecaster())
    valuation_service = ValuationService(market_client=market_client, rag_client=rag_client)
    return RecommendationService(
        forecast_service=forecast_service,
        valuation_service=valuation_service,
        sentiment_client=sentiment_client,
        market_client=market_client,
    )


async def _close_recommendation_service(service: RecommendationService) -> None:
    closers = [
        service.sentiment_client.close,
        service.market_client.close,
        service.forecast_service.market_client.close,
        service.forecast_service.sentiment_client.close,
        service.valuation_service.rag_client.close,
    ]
    seen: set[int] = set()
    for close_fn in closers:
        target = getattr(close_fn, "__self__", None)
        if target is not None and id(target) in seen:
            continue
        if target is not None:
            seen.add(id(target))
        await close_fn()


class RecommendationBatchService:
    """Coordinates recommendation batch execution for manual and scheduled runs."""

    def __init__(self, session: AsyncSession):
        self._session = session
        self._settings_repository = RecommendationSettingsRepository(session)
        self._run_repository = RecommendationRunRepository(session)
        self._recommendation_repository = RecommendationRepository(session)

    async def execute_run(
        self,
        tenant_id: Optional[str] = None,
        symbols: Optional[List[str]] = None,
        trigger_type: str = "manual",
    ) -> Dict[str, Any]:
        settings_obj = await self._settings_repository.get_settings(tenant_id=tenant_id)
        settings_data = self._settings_repository.to_dict(settings_obj)
        if not settings_data["is_enabled"]:
            raise ValueError("Recommendation generation is disabled in settings")

        target_symbols = [symbol.upper() for symbol in (symbols or settings_data["universe_symbols"] or [])]
        if not target_symbols:
            raise ValueError("No symbols provided and no configured universe is available")

        run = await self._run_repository.create_run(
            tenant_id=tenant_id,
            trigger_type=trigger_type,
            symbols=target_symbols,
            settings_snapshot=settings_data,
        )

        service = _build_recommendation_service()
        try:
            generated: List[Dict[str, Any]] = []
            for symbol in target_symbols:
                recommendation_data = await service.generate_recommendation(
                    symbol=symbol,
                    settings=settings_data,
                )
                await self._recommendation_repository.save_recommendation(
                    tenant_id=tenant_id,
                    symbol=symbol,
                    recommendation=recommendation_data["recommendation"],
                    confidence_score=recommendation_data["confidence"],
                    current_price=recommendation_data["current_price"],
                    target_price=recommendation_data["target_price"],
                    stop_loss_price=recommendation_data.get("stop_loss_price"),
                    take_profit_price=recommendation_data.get("take_profit_price"),
                    reasoning_text=recommendation_data["reasoning"],
                    risk_factors=recommendation_data.get("risk_factors", []),
                    time_horizon=recommendation_data.get(
                        "time_horizon",
                        settings_data["recommendation_expiry_days"],
                    ),
                    sentiment_score=recommendation_data.get("signal_analysis", {}).get("sentiment_score"),
                    signal_analysis=recommendation_data.get("signal_analysis"),
                    data_sources=recommendation_data.get("data_sources"),
                    run_id=str(run.id),
                )
                generated.append(recommendation_data)

            run = await self._run_repository.mark_completed(str(run.id), len(generated))
            await publish_recommendation_run_completed(
                run_id=str(run.id),
                symbol_count=len(generated),
                trigger_type=trigger_type,
                tenant_id=tenant_id,
            )
            return {
                "run": self._run_repository.to_dict(run),
                "recommendations": generated,
            }
        except Exception as exc:
            await self._run_repository.mark_failed(str(run.id), str(exc))
            raise
        finally:
            await _close_recommendation_service(service)

    async def execute_due_schedules(self, now_utc: Optional[datetime] = None) -> List[Dict[str, Any]]:
        current_utc = now_utc or datetime.now(timezone.utc)
        settings_records = await self._list_scheduler_enabled_settings()
        results: List[Dict[str, Any]] = []

        for settings_obj in settings_records:
            settings_data = self._settings_repository.to_dict(settings_obj)
            if not _cron_matches(
                settings_data["scheduler_cron"],
                current_utc,
                settings_data["scheduler_timezone"],
            ):
                continue

            window_start = _truncate_to_minute(
                _to_timezone(current_utc, settings_data["scheduler_timezone"])
            ).astimezone(timezone.utc)

            already_run = await self._run_repository.has_window_run(
                tenant_id=str(settings_obj.tenant_id),
                trigger_type="scheduler",
                window_start_utc=window_start,
            )
            if already_run:
                continue

            try:
                result = await self.execute_run(
                    tenant_id=str(settings_obj.tenant_id),
                    symbols=settings_data["universe_symbols"],
                    trigger_type="scheduler",
                )
                results.append(result["run"])
            except Exception as exc:
                logger.error(
                    "Scheduled recommendation run failed for tenant %s: %s",
                    settings_obj.tenant_id,
                    exc,
                    exc_info=True,
                )
        return results

    async def _list_scheduler_enabled_settings(self) -> List[RecommendationSettings]:
        stmt: Select = select(RecommendationSettings).where(
            RecommendationSettings.is_enabled.is_(True),
            RecommendationSettings.scheduler_enabled.is_(True),
        )
        result = await self._session.execute(stmt)
        return list(result.scalars().all())


def _to_timezone(dt: datetime, tz_name: str) -> datetime:
    try:
        return dt.astimezone(ZoneInfo(tz_name))
    except ZoneInfoNotFoundError:
        return dt.astimezone(timezone.utc)


def _truncate_to_minute(dt: datetime) -> datetime:
    return dt.replace(second=0, microsecond=0)


def _cron_matches(cron_expression: str, now_utc: datetime, timezone_name: str) -> bool:
    parts = cron_expression.strip().split()
    if len(parts) != 5:
        return False

    local_now = _to_timezone(now_utc, timezone_name)
    minute, hour, day, month, weekday = parts
    cron_weekday = (local_now.weekday() + 1) % 7
    return (
        _field_matches(minute, local_now.minute, 0, 59)
        and _field_matches(hour, local_now.hour, 0, 23)
        and _field_matches(day, local_now.day, 1, 31)
        and _field_matches(month, local_now.month, 1, 12)
        and _field_matches(weekday, cron_weekday, 0, 6)
    )


def _field_matches(expression: str, value: int, min_value: int, max_value: int) -> bool:
    for token in expression.split(","):
        token = token.strip()
        if not token:
            continue
        if _token_matches(token, value, min_value, max_value):
            return True
    return False


def _token_matches(token: str, value: int, min_value: int, max_value: int) -> bool:
    if token == "*":
        return True

    base, step = token, 1
    if "/" in token:
        base, step_text = token.split("/", 1)
        step = max(1, int(step_text))

    if base == "*":
        return (value - min_value) % step == 0

    if "-" in base:
        start_text, end_text = base.split("-", 1)
        start = int(start_text)
        end = int(end_text)
        return start <= value <= end and (value - start) % step == 0

    candidate = int(base)
    if candidate < min_value or candidate > max_value:
        return False
    return candidate == value
