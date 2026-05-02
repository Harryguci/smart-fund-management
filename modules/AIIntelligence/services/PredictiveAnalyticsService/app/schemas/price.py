from datetime import date, datetime
from typing import List, Optional
from pydantic import BaseModel, Field

class PriceForecastPoint(BaseModel):
    timestamp: str = Field(..., description="ISO 8601 timestamp")
    predicted_price: float = Field(..., description="The main trajectory point")
    confidence_lower: Optional[float] = Field(None, description="Lower bound of confidence interval")
    confidence_upper: Optional[float] = Field(None, description="Upper bound of confidence interval")

class PriceForecastRequest(BaseModel):
    symbol: str = Field(..., example="AAPL")
    horizon_days: int = Field(30, ge=1, le=90)
    include_confidence: bool = True

class PriceForecastResponse(BaseModel):
    symbol: str
    generated_at: datetime
    horizon_days: int
    current_price: float
    points: List[PriceForecastPoint]
    model_version: str
    confidence_level: float = 0.95

class AnalysisReportResponse(BaseModel):
    symbol: str
    generated_at: datetime
    content: str
    metadata: Optional[dict] = None
    forecast_id: Optional[int] = None
