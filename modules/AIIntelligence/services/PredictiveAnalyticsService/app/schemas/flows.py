"""Schemas for flows forecast and liquidity alerts."""

from datetime import datetime
from typing import Literal

from pydantic import BaseModel, Field


class FlowsForecastPoint(BaseModel):
    timestamp: str  # ISO 8601
    expectedNetFlow: float
    p10: float
    p90: float


class FlowsForecastResponse(BaseModel):
    fundId: str
    horizonDays: int
    points: list[FlowsForecastPoint] = Field(default_factory=list)


class LiquidityAlertItem(BaseModel):
    id: str
    level: Literal["info", "warning", "critical"]
    title: str
    description: str
    createdAt: str  # ISO 8601


class LiquidityAlertResponse(BaseModel):
    alerts: list[LiquidityAlertItem] = Field(default_factory=list)
