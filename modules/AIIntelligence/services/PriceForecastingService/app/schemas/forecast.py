from datetime import datetime
from typing import List, Optional, Dict, Any, Literal
from pydantic import BaseModel, Field, ConfigDict

ForecastHorizonTierLiteral = Literal["short", "medium", "long"]


def to_camel_case(snake_str: str) -> str:
    """Convert snake_case to camelCase for frontend compatibility."""
    components = snake_str.split('_')
    return components[0] + ''.join(x.title() for x in components[1:])


class PriceForecastRequest(BaseModel):
    """Request for price forecasting."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    symbol: str = Field(..., description="Stock ticker symbol (e.g., AAPL)")
    horizon: int = Field(default=30, ge=1, le=365, description="Forecast horizon in days")
    horizon_tier: Optional[ForecastHorizonTierLiteral] = Field(
        None,
        description="short (7d), medium (30d), or long (90d); overrides horizon when set",
    )
    include_confidence: bool = Field(default=True, description="Include confidence intervals")
    include_technicals: bool = Field(default=True, description="Include technical indicators in analysis")
    include_sentiment: bool = Field(default=True, description="Include sentiment analysis")
    use_ensemble: bool = Field(default=True, description="Use ensemble model (otherwise single model)")


class PriceForecastPoint(BaseModel):
    """Single forecast point."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    date: str = Field(..., description="Forecast date (ISO format)")
    predicted_price: float = Field(..., description="Predicted price")
    confidence_lower: Optional[float] = Field(None, description="Lower bound of confidence interval")
    confidence_upper: Optional[float] = Field(None, description="Upper bound of confidence interval")


class PriceForecastResponse(BaseModel):
    """Response for price forecasting."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    symbol: str = Field(..., description="Stock ticker symbol")
    current_price: float = Field(..., description="Current market price")
    horizon: int = Field(default=30, description="Forecast horizon in days")
    horizon_tier: Optional[ForecastHorizonTierLiteral] = Field(None, description="Horizon tier used")
    predictions: List[PriceForecastPoint] = Field(..., description="Forecast predictions")
    model_version: str = Field(..., description="Model version used for forecasting")
    generated_at: str = Field(..., description="Forecast generation timestamp")
    confidence_score: float = Field(..., ge=0.0, le=1.0, description="Overall confidence score")
    models_used: List[str] = Field(default_factory=list, description="List of models used in the ensemble")
    model_weights: dict = Field(default_factory=dict, description="Weights assigned to each model in the ensemble")


class MultiHorizonForecastRequest(BaseModel):
    """Request to generate short (7d), medium (30d), and long (90d) forecasts in one call."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    symbol: str = Field(..., description="Stock ticker symbol")
    include_confidence: bool = Field(default=True, description="Include confidence intervals")
    include_sentiment: bool = Field(default=True, description="Include sentiment analysis")
    use_ensemble: bool = Field(default=True, description="Use ensemble model")


class MultiHorizonForecastResponse(BaseModel):
    """Response containing short/medium/long horizon forecasts for a symbol."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    symbol: str = Field(..., description="Stock ticker symbol")
    generated_at: str = Field(..., description="Forecast generation timestamp")
    tiers: Dict[str, PriceForecastResponse] = Field(
        ...,
        description="Forecasts keyed by tier: 'short' (7d), 'medium' (30d), 'long' (90d)",
    )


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


# Frontend-aligned schemas
class FairValueRequestFrontend(BaseModel):
    """Frontend-aligned request for fair value calculation."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)
    
    symbol: str = Field(..., description="Stock ticker symbol")
    method: Optional[str] = Field("ensemble", description="Valuation method to use")
    include_sentiment_adjustment: Optional[bool] = Field(False, description="Include sentiment adjustment")


class FairValueResponseFrontend(BaseModel):
    """Frontend-aligned response for fair value calculation."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)
    
    symbol: str = Field(..., description="Stock ticker symbol")
    current_price: float = Field(..., alias="currentPrice", description="Current market price")
    fair_value: float = Field(..., alias="fairValue", description="Calculated fair value")
    method: str = Field(..., description="Method used for valuation")
    upside: float = Field(..., description="Upside percentage")
    recommendation: str = Field(..., description="Recommendation (BUY/SELL/HOLD)")
    confidence_score: float = Field(..., alias="confidenceScore", ge=0.0, le=1.0, description="Confidence score")
    assumptions: Dict[str, Any] = Field(default_factory=dict, description="Assumptions used in valuation")
    generated_at: str = Field(..., alias="generatedAt", description="Analysis timestamp")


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


# Frontend-aligned schemas for recommendations
class RecommendationFrontend(BaseModel):
    """Frontend-aligned recommendation schema."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)
    
    symbol: str = Field(..., description="Stock ticker symbol")
    recommendation: str = Field(..., description="Recommendation (BUY/SELL/HOLD)")
    confidence: float = Field(..., ge=0.0, le=1.0, description="Confidence score")
    targetPrice: float = Field(..., description="Target price")
    stopLoss: Optional[float] = Field(None, description="Stop loss price")
    takeProfit: Optional[float] = Field(None, description="Take profit price")
    reasoning: str = Field(..., description="Reasoning for recommendation")
    riskFactors: List[str] = Field(default_factory=list, description="Risk factors")
    timeHorizon: int = Field(30, description="Time horizon in days")
    generatedAt: str = Field(..., description="Recommendation generation timestamp")


class RecommendationHistoryItemFrontend(BaseModel):
    """Historical recommendation snapshot with realized outcome data."""

    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    id: str
    runId: Optional[str] = None
    symbol: str
    recommendation: str
    confidenceScore: Optional[float] = None
    currentPrice: Optional[float] = None
    currentMarketPrice: Optional[float] = None
    targetPrice: Optional[float] = None
    stopLossPrice: Optional[float] = None
    takeProfitPrice: Optional[float] = None
    reasoningText: Optional[str] = None
    riskFactors: List[str] = Field(default_factory=list)
    signalAnalysis: Dict[str, Any] = Field(default_factory=dict)
    dataSources: Dict[str, Any] = Field(default_factory=dict)
    portfolioWeight: Optional[float] = None
    timeHorizonDays: Optional[int] = None
    recommendationScope: Optional[str] = None
    outcomeStatus: Optional[str] = None
    realizedReturnPct: Optional[float] = None
    sentimentScore: Optional[float] = None
    createdAt: str
    expiresAt: Optional[str] = None


class RecommendationHistoryResponseFrontend(BaseModel):
    """Recommendation history response."""

    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    symbol: str
    currentMarketPrice: Optional[float] = None
    history: List[RecommendationHistoryItemFrontend] = Field(default_factory=list)


class RecommendationSettingsFrontend(BaseModel):
    """Admin-configurable recommendation settings."""

    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    isEnabled: bool = True
    schedulerEnabled: bool = False
    schedulerCron: str = "0 7 * * 1-5"
    schedulerTimezone: str = "UTC"
    universeSymbols: List[str] = Field(default_factory=list)
    forecastHorizonDays: int = 30
    sentimentLookbackDays: int = 7
    minConfidenceThreshold: float = 0.65
    buyUpsideThresholdPct: float = 10.0
    sellDownsideThresholdPct: float = 10.0
    strongBuyUpsideThresholdPct: float = 15.0
    strongSellDownsideThresholdPct: float = 15.0
    positiveForecastThresholdPct: float = 2.0
    negativeForecastThresholdPct: float = 2.0
    stopLossPct: float = 8.0
    takeProfitPct: float = 12.0
    recommendationExpiryDays: int = 30
    maxPortfolioWeightForBuy: float = 0.10
    allowHoldRecommendations: bool = True


class RecommendationRunRequestFrontend(BaseModel):
    """Manual execution request for recommendation analysis."""

    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    symbols: List[str] = Field(default_factory=list)
    triggerType: str = "manual"


class RecommendationRunResponseFrontend(BaseModel):
    """Recommendation run metadata."""

    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)

    id: str
    tenantId: str
    triggerType: str
    status: str
    symbols: List[str] = Field(default_factory=list)
    generatedCount: int = 0
    errorText: Optional[str] = None
    createdAt: Optional[str] = None
    startedAt: Optional[str] = None
    completedAt: Optional[str] = None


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


# Frontend-aligned schemas for stress testing
class StressTestRequestFrontend(BaseModel):
    """Frontend-aligned request for stress test."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)
    
    portfolio_holdings: List[Dict[str, Any]] = Field(..., description="Portfolio holdings list")
    scenarios: Optional[List[Dict[str, Any]]] = Field(default_factory=list, description="Stress test scenarios")


class StressTestScenarioResultFrontend(BaseModel):
    """Frontend-aligned stress test scenario result."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)
    
    scenario_name: str = Field(..., alias="scenarioName", description="Scenario name")
    portfolio_value_before: float = Field(..., alias="portfolioValueBefore", description="Portfolio value before")
    portfolio_value_after: float = Field(..., alias="portfolioValueAfter", description="Portfolio value after")
    loss: float = Field(..., description="Loss amount")
    loss_percent: float = Field(..., alias="lossPercent", description="Loss percentage")
    var_95: Optional[float] = Field(None, alias="var95", description="Value at Risk (95%)")
    worst_case_loss: Optional[float] = Field(None, alias="worstCaseLoss", description="Worst case loss")
    holdings_impact: List[Dict[str, Any]] = Field(..., alias="holdingsImpact", description="Impact per holding")


class StressTestResponseFrontend(BaseModel):
    """Frontend-aligned stress test response."""
    model_config = ConfigDict(populate_by_name=True, alias_generator=to_camel_case)
    
    scenarios: List[StressTestScenarioResultFrontend] = Field(..., description="Scenario results")
    current_portfolio_value: float = Field(..., alias="currentPortfolioValue", description="Current portfolio value")
    total_risk_exposure: float = Field(..., alias="totalRiskExposure", description="Total risk exposure")
    recommendations: List[str] = Field(default_factory=list, description="Risk mitigation recommendations")
    generated_at: str = Field(..., alias="generatedAt", description="Analysis timestamp")


class HealthResponse(BaseModel):
    """Health check response."""
    status: str = Field(..., description="Service status")
    service: str = Field(..., description="Service name")
    version: str = Field(..., description="Service version")
    models_loaded: bool = Field(..., description="Whether ML models are loaded")
    timestamp: datetime = Field(..., description="Health check timestamp")
