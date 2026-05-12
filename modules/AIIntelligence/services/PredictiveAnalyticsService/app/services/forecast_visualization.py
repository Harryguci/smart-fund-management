"""Helpers for forecast chart data and chart image generation."""

from __future__ import annotations

import logging
from datetime import datetime
from typing import Any, Dict, Iterable, List, Optional

from app.core.config import settings
from app.services.chart_generator import ChartGenerator

logger = logging.getLogger(__name__)


def _extract_point_timestamp(point: Dict[str, Any], fallback_index: int) -> str:
    ts = point.get("timestamp") or point.get("date")
    if ts:
        return str(ts)
    dt = datetime.utcnow()
    return dt.isoformat().replace("+00:00", "Z")


def build_forecast_chart_data(
    symbol: str,
    current_price: float,
    forecast_points: Iterable[Dict[str, Any]],
    historical_prices: Optional[Iterable[float]] = None,
) -> Dict[str, Any]:
    """Build a graph-friendly payload for frontend charting."""
    history_series = []
    if historical_prices:
        for idx, price in enumerate(historical_prices):
            history_series.append(
                {
                    "index": idx,
                    "price": float(price),
                }
            )

    forecast_series = []
    for idx, point in enumerate(forecast_points):
        forecast_series.append(
            {
                "timestamp": _extract_point_timestamp(point, idx),
                "predicted_price": float(point.get("predicted_price", 0.0)),
                "confidence_lower": point.get("confidence_lower"),
                "confidence_upper": point.get("confidence_upper"),
            }
        )

    return {
        "symbol": symbol.upper(),
        "current_price": float(current_price),
        "history_series": history_series,
        "forecast_series": forecast_series,
    }


def render_forecast_chart(
    symbol: str,
    current_price: float,
    forecast_points: Iterable[Dict[str, Any]],
    historical_prices: Optional[Iterable[float]] = None,
) -> Optional[str]:
    """Render a PNG forecast chart and return the file path if available."""
    try:
        generator = ChartGenerator(output_dir=settings.REPORTS_DIR)
        return generator.generate_forecast_chart(
            symbol=symbol,
            forecast_points=list(forecast_points),
            current_price=current_price,
            historical_prices=list(historical_prices) if historical_prices else None,
        )
    except Exception as e:
        logger.warning("Unable to render forecast chart for %s: %s", symbol, e, exc_info=True)
        return None
