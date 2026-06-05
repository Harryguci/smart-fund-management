"""Forecast horizon tier definitions (short / medium / long)."""

from __future__ import annotations

from enum import Enum
from typing import Dict, List, Optional


class ForecastHorizonTier(str, Enum):
    SHORT = "short"
    MEDIUM = "medium"
    LONG = "long"


TIER_HORIZON_DAYS: Dict[ForecastHorizonTier, int] = {
    ForecastHorizonTier.SHORT: 7,
    ForecastHorizonTier.MEDIUM: 30,
    ForecastHorizonTier.LONG: 90,
}

TIER_LABELS_VI: Dict[ForecastHorizonTier, str] = {
    ForecastHorizonTier.SHORT: "Ngắn hạn",
    ForecastHorizonTier.MEDIUM: "Trung hạn",
    ForecastHorizonTier.LONG: "Dài hạn",
}

# Model preference order per tier (first match wins when data allows)
TIER_MODEL_PREFERENCE: Dict[ForecastHorizonTier, List[str]] = {
    ForecastHorizonTier.SHORT: ["boosting", "sarima", "statistical"],
    ForecastHorizonTier.MEDIUM: ["transformer-tft", "boosting", "sarima", "statistical"],
    ForecastHorizonTier.LONG: ["statistical", "sarima", "boosting"],
}

# EOD lookback window (days) per tier
TIER_EOD_LOOKBACK_DAYS: Dict[ForecastHorizonTier, int] = {
    ForecastHorizonTier.SHORT: 365,
    ForecastHorizonTier.MEDIUM: 730,
    ForecastHorizonTier.LONG: 730,
}


def tier_from_horizon_days(days: int) -> Optional[ForecastHorizonTier]:
    for tier, horizon in TIER_HORIZON_DAYS.items():
        if horizon == days:
            return tier
    return None


def resolve_horizon_days(
    *,
    horizon_tier: Optional[str] = None,
    horizon_days: Optional[int] = None,
) -> int:
    """Resolve horizon_days from tier or explicit days (tier takes precedence)."""
    if horizon_tier:
        try:
            tier = ForecastHorizonTier(horizon_tier.strip().lower())
            return TIER_HORIZON_DAYS[tier]
        except ValueError:
            pass
    if horizon_days is not None:
        return horizon_days
    return TIER_HORIZON_DAYS[ForecastHorizonTier.MEDIUM]


def all_tiers() -> List[ForecastHorizonTier]:
    return list(ForecastHorizonTier)
