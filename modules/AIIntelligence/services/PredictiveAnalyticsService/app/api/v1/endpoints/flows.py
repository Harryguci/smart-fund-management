"""Flows forecast and liquidity alerts endpoints."""

from __future__ import annotations

import asyncio
import logging
import math
import uuid
from datetime import date, datetime, timedelta, timezone

from fastapi import APIRouter, Depends, Request

from app.core.config import settings
from app.core.security import UserContext, require_finance_admin
from app.integrations.rabbitmq import publish_forecast_updated
from app.schemas.flows import (
    EodBenchmarkContext,
    FlowsForecastPoint,
    FlowsForecastResponse,
    LiquidityAlertItem,
    LiquidityAlertResponse,
)
from app.services.flows_client import aggregate_net_flow_by_day, fetch_flows
from app.services.market_data_client import avg_daily_close_return_pct, fetch_eod_bars

logger = logging.getLogger(__name__)

router = APIRouter()

# Fraction of mean to use for p10/p90 spread when we have no std (MVP)
P10_P90_SPREAD = 0.25

# Threshold: mean daily net flow over last 7 days below this triggers a warning (outflow)
OUTFLOW_WARNING_DAILY_THRESHOLD = -50000.0

# Cumulative forecast outflow over next 7 days above this (abs) triggers alert
CUMULATIVE_OUTFLOW_ALERT_THRESHOLD = 100000.0


def _get_bearer_token(request: Request) -> str:
    auth = request.headers.get("Authorization") or ""
    if auth.startswith("Bearer "):
        return auth[7:].strip()
    return ""


@router.get(
    "/forecast",
    response_model=FlowsForecastResponse,
    summary="Flows forecast",
)
async def get_flows_forecast(
    fundId: str,
    horizonDays: int,
    request: Request,
    current_user: UserContext = Depends(require_finance_admin),
) -> FlowsForecastResponse:
    """
    Return a time series of expected net flows for a fund.
    Uses historical flows from FundBalanceService; if unavailable returns empty points.
    """
    if not (settings.FUND_BALANCE_SERVICE_URL and settings.FUND_BALANCE_SERVICE_URL.strip()):
        return FlowsForecastResponse(fundId=fundId, horizonDays=horizonDays, points=[])

    token = _get_bearer_token(request)
    to_d = date.today()
    from_d = to_d - timedelta(days=90)
    raw = await fetch_flows(fundId, token, from_date=from_d, to_date=to_d)
    by_day = aggregate_net_flow_by_day(raw)

    eod_benchmark: EodBenchmarkContext | None = None
    if settings.MARKET_DATA_SERVICE_URL and settings.MARKET_DATA_SERVICE_URL.strip():
        bench_sym = (settings.MARKET_DATA_EOD_BENCHMARK_SYMBOL or "SPY").strip().upper()
        bench_ex = (settings.MARKET_DATA_EOD_BENCHMARK_EXCHANGE or "").strip().upper() or None
        eod_raw = await fetch_eod_bars(
            bench_sym,
            token,
            exchange=bench_ex,
            from_date=from_d,
            to_date=to_d,
            limit=500,
        )
        if eod_raw:
            eod_benchmark = EodBenchmarkContext(
                symbol=bench_sym,
                exchange=bench_ex,
                barCount=len(eod_raw),
                avgDailyReturnPct=avg_daily_close_return_pct(eod_raw),
            )

    if not by_day:
        # No history: return horizon_days points with zero
        points = []
        for i in range(1, horizonDays + 1):
            d = date.today() + timedelta(days=i)
            ts = datetime(d.year, d.month, d.day, tzinfo=timezone.utc).isoformat().replace("+00:00", "Z")
            points.append(
                FlowsForecastPoint(
                    timestamp=ts,
                    expectedNetFlow=0.0,
                    p10=0.0,
                    p90=0.0,
                )
            )
        resp = FlowsForecastResponse(
            fundId=fundId,
            horizonDays=horizonDays,
            points=points,
            eodBenchmark=eod_benchmark,
        )
        asyncio.create_task(
            publish_forecast_updated(fundId, horizonDays, len(points))
        )
        return resp

    daily_values = list(by_day.values())
    mean_flow = sum(daily_values) / len(daily_values)
    n = len(daily_values)
    variance = (sum((x - mean_flow) ** 2 for x in daily_values) / n) if n else 0.0
    std = math.sqrt(variance) if variance > 0 else abs(mean_flow) * P10_P90_SPREAD
    p10_offset = -1.28 * std if std else mean_flow * -P10_P90_SPREAD
    p90_offset = 1.28 * std if std else mean_flow * P10_P90_SPREAD

    points = []
    for i in range(1, horizonDays + 1):
        d = date.today() + timedelta(days=i)
        ts = datetime(d.year, d.month, d.day, tzinfo=timezone.utc).isoformat().replace("+00:00", "Z")
        points.append(
            FlowsForecastPoint(
                timestamp=ts,
                expectedNetFlow=round(mean_flow, 2),
                p10=round(mean_flow + p10_offset, 2),
                p90=round(mean_flow + p90_offset, 2),
            )
        )
    resp = FlowsForecastResponse(
        fundId=fundId,
        horizonDays=horizonDays,
        points=points,
        eodBenchmark=eod_benchmark,
    )
    asyncio.create_task(
        publish_forecast_updated(fundId, horizonDays, len(points))
    )
    return resp


@router.get(
    "/liquidity-alerts",
    response_model=LiquidityAlertResponse,
    summary="Liquidity alerts",
)
async def get_liquidity_alerts(
    fundId: str,
    request: Request,
    current_user: UserContext = Depends(require_finance_admin),
) -> LiquidityAlertResponse:
    """
    Return current liquidity-related alerts for a fund.
    Uses simple rules on recent flows and forecast; returns empty list if no URL or no alerts.
    """
    alerts: list[LiquidityAlertItem] = []
    if not (settings.FUND_BALANCE_SERVICE_URL and settings.FUND_BALANCE_SERVICE_URL.strip()):
        return LiquidityAlertResponse(alerts=alerts)

    token = _get_bearer_token(request)
    to_d = date.today()
    from_d = to_d - timedelta(days=30)
    raw = await fetch_flows(fundId, token, from_date=from_d, to_date=to_d)
    by_day = aggregate_net_flow_by_day(raw)

    now_iso = datetime.now(timezone.utc).isoformat().replace("+00:00", "Z")

    if by_day:
        daily_values = list(by_day.values())
        mean_flow = sum(daily_values) / len(daily_values)
        # Last 7 days
        recent_dates = sorted(by_day.keys(), reverse=True)[:7]
        recent_flows = [by_day[d] for d in recent_dates]
        recent_mean = sum(recent_flows) / len(recent_flows) if recent_flows else 0.0
        cumulative_7d_forecast = mean_flow * 7

        if recent_mean < OUTFLOW_WARNING_DAILY_THRESHOLD:
            alerts.append(
                LiquidityAlertItem(
                    id=f"alert-{uuid.uuid4().hex[:8]}",
                    level="warning",
                    title="Recent net outflows",
                    description=f"Average daily net flow over the last 7 days is {recent_mean:,.0f}. Consider monitoring liquidity.",
                    createdAt=now_iso,
                )
            )
        if cumulative_7d_forecast < -CUMULATIVE_OUTFLOW_ALERT_THRESHOLD:
            alerts.append(
                LiquidityAlertItem(
                    id=f"alert-{uuid.uuid4().hex[:8]}",
                    level="critical",
                    title="High probability of large net outflows",
                    description=f"Projected 7-day net outflows (baseline) are approximately {abs(cumulative_7d_forecast):,.0f}. Review liquidity buffers.",
                    createdAt=now_iso,
                )
            )

    return LiquidityAlertResponse(alerts=alerts)
