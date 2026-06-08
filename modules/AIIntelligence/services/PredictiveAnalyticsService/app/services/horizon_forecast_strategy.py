"""Multi-horizon forecast helpers and tier-aware model selection."""

from __future__ import annotations

import asyncio
import logging
from datetime import datetime
from typing import Any, Dict, List, Optional

from app.core.horizon_tiers import (
    ForecastHorizonTier,
    TIER_EOD_LOOKBACK_DAYS,
    TIER_HORIZON_DAYS,
    TIER_MODEL_PREFERENCE,
    all_tiers,
)
from app.models.model_registry import ModelSelectionResult, get_best_model_for_symbol
from app.schemas.price import (
    HorizonSummaryRow,
    MultiHorizonForecastResponse,
    PriceForecastResponse,
)
from app.services.forecast_visualization import build_forecast_chart_data, render_forecast_chart

logger = logging.getLogger(__name__)


def select_model_for_tier(
    symbol: str,
    n_eod_bars: int,
    tier: ForecastHorizonTier,
) -> ModelSelectionResult:
    """Pick model type respecting tier preference order and data availability."""
    auto = get_best_model_for_symbol(symbol, n_eod_bars)
    preferences = TIER_MODEL_PREFERENCE[tier]

    rank = {name: idx for idx, name in enumerate(preferences)}
    auto_rank = rank.get(auto.model_type, 999)

    for preferred in preferences:
        pref_rank = rank[preferred]
        if pref_rank > auto_rank:
            continue
        if preferred == "transformer-tft" and auto.model_type == "transformer-tft":
            return auto
        if preferred == "boosting" and n_eod_bars >= 120:
            return ModelSelectionResult(
                model_type="boosting",
                model_version="boosting-v1.0",
                data_quality=auto.data_quality,
                reason=f"{symbol}: tier={tier.value} -> boosting",
            )
        if preferred == "sarima" and n_eod_bars >= 60:
            return ModelSelectionResult(
                model_type="sarima",
                model_version="sarima-v1.0",
                data_quality=auto.data_quality,
                reason=f"{symbol}: tier={tier.value} -> sarima",
            )
        if preferred == "statistical" and n_eod_bars >= 20:
            return ModelSelectionResult(
                model_type="statistical",
                model_version="statistical-v1.1",
                data_quality=auto.data_quality,
                reason=f"{symbol}: tier={tier.value} -> statistical",
            )

    return auto


def _forecast_result_to_summary(
    tier: ForecastHorizonTier, forecast: PriceForecastResponse
) -> HorizonSummaryRow:
    target = None
    change_pct = None
    if forecast.points:
        target = forecast.points[-1].predicted_price
        if forecast.current_price and forecast.current_price > 0 and target is not None:
            change_pct = ((target / forecast.current_price) - 1) * 100
    return HorizonSummaryRow(
        tier=tier.value,
        horizon_days=forecast.horizon_days,
        target_price=target,
        change_pct=round(change_pct, 2) if change_pct is not None else None,
        confidence_level=forecast.confidence_level,
        model_version=forecast.model_version,
    )


def build_multi_horizon_summary(
    tiers: Dict[str, PriceForecastResponse],
) -> List[HorizonSummaryRow]:
    return [
        _forecast_result_to_summary(ForecastHorizonTier(t), tiers[t])
        for t in ("short", "medium", "long")
        if t in tiers
    ]


def render_compare_chart(
    symbol: str,
    tiers: Dict[str, PriceForecastResponse],
) -> tuple[Optional[str], Optional[Dict[str, Any]]]:
    """Render a comparison chart for all three horizon tiers."""
    if not tiers:
        return None, None

    try:
        from app.core.config import settings
        from app.services.chart_generator import ChartGenerator

        generator = ChartGenerator(output_dir=settings.REPORTS_DIR)
        model_predictions: Dict[str, List[float]] = {}
        current_price = next(iter(tiers.values())).current_price
        max_horizon = 0

        for tier_name in ("short", "medium", "long"):
            fc = tiers.get(tier_name)
            if not fc or not fc.points:
                continue
            model_predictions[tier_name] = [p.predicted_price for p in fc.points]
            max_horizon = max(max_horizon, len(fc.points))

        if len(model_predictions) < 2:
            return None, None

        path = generator.generate_model_comparison_chart(
            symbol=symbol,
            model_predictions=model_predictions,
            current_price=current_price,
            horizon_days=max_horizon or 90,
        )
        chart_data = {
            "symbol": symbol.upper(),
            "current_price": current_price,
            "series": [
                {
                    "tier": tier_name,
                    "horizon_days": tiers[tier_name].horizon_days,
                    "points": [
                        {"timestamp": p.timestamp, "predicted_price": p.predicted_price}
                        for p in tiers[tier_name].points
                    ],
                }
                for tier_name in ("short", "medium", "long")
                if tier_name in tiers
            ],
        }
        return path, chart_data
    except Exception as e:
        logger.warning("Compare chart failed for %s: %s", symbol, e)
        return None, None


async def gather_multi_horizon_forecasts(
    orchestrator: Any,
    symbol: str,
    *,
    include_confidence: bool = True,
    force_refresh: bool = False,
    bearer_token: Optional[str] = None,
    skip_sarima: bool = False,
    persist_forecast: bool = True,
) -> MultiHorizonForecastResponse:
    """Run forecasts for all tiers in parallel."""
    tasks = [
        orchestrator.get_price_forecast(
            symbol=symbol,
            horizon_days=TIER_HORIZON_DAYS[tier],
            horizon_tier=tier.value,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
            bearer_token=bearer_token,
            skip_sarima=skip_sarima,
            persist_forecast=persist_forecast,
        )
        for tier in all_tiers()
    ]
    if persist_forecast:
        results = await asyncio.gather(*tasks, return_exceptions=True)
    else:
        results = []
        for task in tasks:
            results.append(await task)

    tiers_map: Dict[str, PriceForecastResponse] = {}
    for tier, result in zip(all_tiers(), results):
        if isinstance(result, Exception):
            logger.error("Multi-horizon forecast failed for %s/%s: %s", symbol, tier.value, result)
            continue
        tiers_map[tier.value] = result

    compare_path, compare_data = render_compare_chart(symbol, tiers_map)
    generated_at = datetime.utcnow()
    if tiers_map:
        generated_at = max(r.generated_at for r in tiers_map.values())

    return MultiHorizonForecastResponse(
        symbol=symbol.upper(),
        generated_at=generated_at,
        tiers=tiers_map,
        summary=build_multi_horizon_summary(tiers_map),
        compare_chart_path=compare_path,
        compare_chart_data=compare_data,
    )
