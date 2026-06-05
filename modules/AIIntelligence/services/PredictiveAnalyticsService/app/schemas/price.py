from datetime import date, datetime
from typing import List, Optional, Any, Dict, Literal
from pydantic import BaseModel, Field

ForecastHorizonTierLiteral = Literal["short", "medium", "long"]


class PriceForecastPoint(BaseModel):
    timestamp: str = Field(..., description="ISO 8601 timestamp")
    predicted_price: float = Field(..., description="The main trajectory point")
    confidence_lower: Optional[float] = Field(None, description="Lower bound of confidence interval")
    confidence_upper: Optional[float] = Field(None, description="Upper bound of confidence interval")


class PriceForecastRequest(BaseModel):
    symbol: str = Field(..., example="AAPL")
    horizon_days: int = Field(30, ge=1, le=90)
    horizon_tier: Optional[ForecastHorizonTierLiteral] = Field(
        None,
        description="short (7d), medium (30d), or long (90d); overrides horizon_days when set",
    )
    include_confidence: bool = True


class PriceForecastResponse(BaseModel):
    symbol: str
    generated_at: datetime
    horizon_days: int
    horizon_tier: Optional[ForecastHorizonTierLiteral] = None
    current_price: float
    points: List[PriceForecastPoint]
    model_version: str
    confidence_level: float = 0.95
    chart_path: Optional[str] = None
    chart_data: Optional[Dict[str, Any]] = None
    chart_paths: List[str] = Field(default_factory=list)


class HorizonSummaryRow(BaseModel):
    tier: ForecastHorizonTierLiteral
    horizon_days: int
    target_price: Optional[float] = None
    change_pct: Optional[float] = None
    confidence_level: Optional[float] = None
    model_version: Optional[str] = None


class MultiHorizonForecastResponse(BaseModel):
    symbol: str
    generated_at: datetime
    tiers: Dict[ForecastHorizonTierLiteral, PriceForecastResponse]
    summary: List[HorizonSummaryRow] = Field(default_factory=list)
    compare_chart_path: Optional[str] = None
    compare_chart_data: Optional[Dict[str, Any]] = None


class AnalysisReportResponse(BaseModel):
    symbol: str
    generated_at: datetime
    content: str
    metadata: Optional[dict] = None
    forecast_id: Optional[int] = None
    file_path: Optional[str] = None
    status: Optional[str] = "completed"


class AnalysisReportSummaryItem(BaseModel):
    symbol: str
    generated_at: datetime
    status: str
    has_file: bool
    report_id: int


class AnalysisTriggerRequest(BaseModel):
    symbols: List[str] = Field(
        ...,
        description="List of symbols, or ['*'] for all active symbols",
        example=["VNM", "AAPL"]
    )
    force_regenerate: bool = Field(
        False,
        description="If True, regenerate even if a report already exists"
    )


class AnalysisTriggerResponse(BaseModel):
    symbols_requested: List[str]
    completed: int
    failed: int
    skipped: int
    total: int


class AnalysisSchedulerSettingsResponse(BaseModel):
    enabled: bool
    cron_expression: str
    symbol_filter: List[str]
    last_run_at: Optional[datetime] = None
    updated_at: datetime


class AnalysisSchedulerSettingsRequest(BaseModel):
    enabled: Optional[bool] = None
    cron_expression: Optional[str] = Field(
        None,
        description="Standard 5-field cron expression (e.g. '0 6 * * 1-5')"
    )
    symbol_filter: Optional[List[str]] = Field(
        None,
        description="List of symbols, or ['*'] for all active symbols"
    )
