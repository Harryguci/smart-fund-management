"""Horizon tier definitions for PriceForecastingService."""

from typing import Dict, Optional

TIER_HORIZON_DAYS: Dict[str, int] = {
    "short": 7,
    "medium": 30,
    "long": 90,
}


def resolve_horizon(
    *,
    horizon_tier: Optional[str] = None,
    horizon: Optional[int] = None,
) -> tuple[int, Optional[str]]:
    if horizon_tier:
        tier = horizon_tier.strip().lower()
        if tier in TIER_HORIZON_DAYS:
            return TIER_HORIZON_DAYS[tier], tier
    days = horizon if horizon is not None else 30
    for tier, d in TIER_HORIZON_DAYS.items():
        if d == days:
            return days, tier
    return days, None
