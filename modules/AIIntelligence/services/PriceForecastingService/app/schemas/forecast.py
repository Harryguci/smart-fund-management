from datetime import datetime
from typing import List, Optional
from pydantic import BaseModel, Field


class PriceForecastRequest(BaseModel):
    """Request for price forecasting."""
    symbol: str = Field(..., description="Stock ticker symbol (e.g., AAPL)")
    horizon: int = Field(default=30, ge=1, le=365, description="Forecast horizon in days")
    include_confidence: bool = Field(default=True, description="Include confidence intervals")
    include_technicals: bool = Field(default=True, description="Include technical indicators in analysis")
    include_sentiment: bool = Field(default=True, description="Include sentiment analysis")
    use_ensemble: bool = Field(default=True, description="Use ensemble model (otherwise single model)")


class PriceForecastPoint(BaseModel):
    """Single forecast point."""
    date: str = Field(..., description="Forecast date (ISO format)")
    predicted_price: float = Field(..., description="Predicted price")
    confidence_lower: Optional[float] = Field(None, description="Lower bound of confidence interval")
    confidence_upper: Optional[float] = Field(None, description="Upper bound of confidence interval")


class PriceForecastResponse(BaseModel):
    """Response for price forecasting."""
    symbol: str = Field(..., description="Stock ticker symbol")
    current_price: float = Field(..., description="Current market price")
    predictions: List[PriceForecastPoint] = Field(..., description="Forecast predictions")
    model_version: str = Field(..., description="Model version used for forecasting")
    generated_at: str = Field(..., description="Forecast generation timestamp")
    confidence_score: float = Field(..., ge=0.0, le=1.0, description="Overall confidence score")
    models_used: List[str] = Field(default_factory=list, description="List of models used in the ensemble")
    model_weights: dict = Field(default_factory=dict, description="Weights assigned to each model in the ensemble")


class FairValueRequest(BaseModel):
    """Request for fair value calculation."""
    symbol: str = Field(..., description="Stock ticker symbol")
    methods: List[str] = Field(default=["dcf", "pe", "pb"], description="Valuation methods to use")


class FairValueResponse(BaseModel):
    """Response for fair value calculation."""
    symbol: str = Field(..., description="Stock ticker symbol")
    dcf_value: Optional[float] = Field(None, description="DCF valuation result")
    pe_based_value: Optional[float] = Field(None, description="P/E based valuation")
    pb_based_value: Optional[float] = Field(None, description="P/B based valuation")
    final_target_price: float = Field(..., description="Final target price")
    current_price: float = Field(..., description="Current market price")
    upside_downside_pct: float = Field(..., description="Upside/downside percentage")
    rating: str = Field(..., description="Valuation rating (Undervalued/Overvalued/Fair)")
    analysis_date: str = Field(..., description="Analysis date")


class RecommendationRequest(BaseModel):
    """Request for trade recommendation."""
    symbol: str = Field(..., description="Stock ticker symbol")
    portfolio_weight: Optional[float] = Field(None, description="Current portfolio weight")


class RecommendationResponse(BaseModel):
    """Response for trade recommendation."""
    symbol: str = Field(..., description="Stock ticker symbol")
    action: str = Field(..., description="Recommended action (STRONG_BUY/BUY/HOLD/SELL/STRONG_SELL)")
    confidence: float = Field(..., ge=0.0, le=1.0, description="Confidence score")
    target_price: float = Field(..., description="Target price")
    stop_loss_price: Optional[float] = Field(None, description="Stop loss price")
    reasoning: str = Field(..., description="Reasoning for recommendation")
    generated_at: str = Field(..., description="Recommendation generation timestamp")


class StressTestRequest(BaseModel):
    """Request for portfolio stress test."""
    portfolio: dict = Field(..., description="Portfolio holdings {symbol: weight}")
    scenario: str = Field(..., description="Stress scenario (market_crash/sector_downturn/inflation)")
    horizon_days: int = Field(default=30, description="Stress test horizon in days")


class StressTestResponse(BaseModel):
    """Response for portfolio stress test."""
    portfolio_impact: float = Field(..., description="Overall portfolio impact percentage")
    worst_case: float = Field(..., description="Worst case scenario impact")
    best_case: float = Field(..., description="Best case scenario impact")
    var_95: float = Field(..., description="Value at Risk (95% confidence)")
    scenario_details: dict = Field(..., description="Detailed scenario results")
    generated_at: str = Field(..., description="Stress test generation timestamp")


class HealthResponse(BaseModel):
    """Health check response."""
    status: str = Field(..., description="Service status")
    service: str = Field(..., description="Service name")
    version: str = Field(..., description="Service version")
    models_loaded: bool = Field(..., description="Whether ML models are loaded")
    timestamp: datetime = Field(..., description="Health check timestamp")