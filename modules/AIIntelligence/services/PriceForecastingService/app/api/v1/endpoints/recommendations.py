from datetime import datetime
from typing import Dict, List, Optional
from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_db
from app.services.forecast_service import ForecastService
from app.services.valuation_service import ValuationService
from app.services.recommendation_service import RecommendationService
from app.integrations.sentiment_client import SentimentClient
from app.integrations.market_data_client import MarketDataClient
from app.schemas.forecast import (
    RecommendationRequest,
    RecommendationResponse,
    RecommendationFrontend,
)

router = APIRouter()


async def get_recommendation_service(
    forecast_service: ForecastService = Depends(get_forecast_service),
    valuation_service: ValuationService = Depends(get_valuation_service),
) -> RecommendationService:
    """
    Dependency to get RecommendationService instance.
    
    Creates sentiment and market data clients, then combines with
    forecast and valuation services.
    """
    sentiment_client = SentimentClient()
    market_client = MarketDataClient()
    return RecommendationService(
        forecast_service=forecast_service,
        valuation_service=valuation_service,
        sentiment_client=sentiment_client,
        market_client=market_client
    )


# Import dependency factories from main
from app.main import get_forecast_service, get_valuation_service


@router.get("/{symbol}", response_model=RecommendationResponse)
async def get_recommendation(
    symbol: str,
    portfolio_weight: Optional[float] = None,
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    UC4: Get AI-generated trade recommendation.
    
    This endpoint combines price forecasts, fair value analysis, and sentiment
    to generate a comprehensive trade recommendation with confidence scoring.
    """
    try:
        # Use the real recommendation service
        recommendation_data = await recommendation_service.generate_recommendation(
            symbol=symbol,
            portfolio_weight=portfolio_weight
        )
        
        # Map to response schema
        return RecommendationResponse(
            symbol=recommendation_data["symbol"],
            action=recommendation_data["recommendation"],
            confidence=recommendation_data["confidence"],
            target_price=recommendation_data["target_price"],
            stop_loss_price=recommendation_data.get("stop_loss_price"),
            reasoning=recommendation_data["reasoning"],
            generated_at=recommendation_data["generated_at"]
        )
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Recommendation generation failed: {str(e)}")


@router.get("/{symbol}/frontend", response_model=RecommendationFrontend)
async def get_recommendation_frontend(
    symbol: str,
    portfolio_weight: Optional[float] = None,
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    Frontend-aligned recommendation endpoint.
    
    Returns recommendation in camelCase format matching TypeScript interfaces.
    """
    try:
        # Use the real recommendation service
        recommendation_data = await recommendation_service.generate_recommendation(
            symbol=symbol,
            portfolio_weight=portfolio_weight
        )
        
        # Map to frontend schema
        return RecommendationFrontend(
            symbol=recommendation_data["symbol"],
            recommendation=recommendation_data["recommendation"],
            confidence=recommendation_data["confidence"],
            targetPrice=recommendation_data["target_price"],
            stopLoss=recommendation_data.get("stop_loss_price"),
            reasoning=recommendation_data["reasoning"],
            riskFactors=recommendation_data.get("risk_factors", []),
            timeHorizon=recommendation_data.get("time_horizon", 30),
            generatedAt=recommendation_data["generated_at"]
        )
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Recommendation generation failed: {str(e)}")


@router.post("/portfolio")
async def get_portfolio_recommendations(
    portfolio: Dict[str, float],
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    Get recommendations for all holdings in a portfolio.
    
    Args:
        portfolio: Dictionary of symbol: weight pairs
    """
    try:
        # Use the real recommendation service
        portfolio_result = await recommendation_service.generate_portfolio_recommendations(
            portfolio=portfolio
        )
        
        return {
            "portfolio_recommendations": portfolio_result["portfolio_recommendations"],
            "portfolio_metrics": portfolio_result["portfolio_metrics"],
            "portfolio_insights": portfolio_result["portfolio_insights"],
            "overall_sentiment": portfolio_result["portfolio_metrics"]["overall_sentiment"],
            "risk_level": _determine_risk_level(portfolio_result["portfolio_metrics"]),
            "generated_at": portfolio_result["generated_at"]
        }
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Portfolio analysis failed: {str(e)}")


@router.post("/portfolio/frontend")
async def get_portfolio_recommendations_frontend(
    portfolio: Dict[str, float],
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    Frontend-aligned portfolio recommendations endpoint.
    """
    try:
        # Use the real recommendation service
        portfolio_result = await recommendation_service.generate_portfolio_recommendations(
            portfolio=portfolio
        )
        
        # Format for frontend consumption
        formatted_recommendations = []
        for rec in portfolio_result["portfolio_recommendations"]:
            formatted_recommendations.append({
                "symbol": rec["symbol"],
                "recommendation": rec["recommendation"],
                "confidence": rec["confidence"],
                "targetPrice": rec["target_price"],
                "stopLoss": rec.get("stop_loss_price"),
                "reasoning": rec["reasoning"],
                "riskFactors": rec.get("risk_factors", []),
                "timeHorizon": rec.get("time_horizon", 30),
                "currentPrice": rec.get("current_price"),
                "portfolioWeight": rec.get("portfolio_weight"),
                "generatedAt": rec["generated_at"]
            })
        
        return {
            "recommendations": formatted_recommendations,
            "portfolioMetrics": {
                "totalBuySignals": portfolio_result["portfolio_metrics"]["total_buy_signals"],
                "totalSellSignals": portfolio_result["portfolio_metrics"]["total_sell_signals"],
                "totalHoldSignals": portfolio_result["portfolio_metrics"]["total_hold_signals"],
                "weightedConfidence": portfolio_result["portfolio_metrics"]["weighted_confidence"],
                "overallSentiment": portfolio_result["portfolio_metrics"]["overall_sentiment"]
            },
            "portfolioInsights": portfolio_result["portfolio_insights"],
            "riskLevel": _determine_risk_level(portfolio_result["portfolio_metrics"]),
            "generatedAt": portfolio_result["generated_at"]
        }
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Portfolio analysis failed: {str(e)}")


@router.get("/{symbol}/history")
async def get_recommendation_history(
    symbol: str,
    days: int = 30,
    db: AsyncSession = Depends(get_db)
):
    """
    Get historical recommendations for a symbol.
    """
    try:
        # TODO: Implement actual historical data retrieval
        return {
            "symbol": symbol,
            "history": [],
            "message": "Historical recommendation data will be available once recommendations are generated"
        }
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Failed to retrieve history: {str(e)}")


def _determine_risk_level(portfolio_metrics: Dict) -> str:
    """Determine overall risk level based on portfolio metrics."""
    weighted_confidence = portfolio_metrics.get("weighted_confidence", 0.5)
    buy_ratio = portfolio_metrics.get("total_buy_signals", 0) / max(
        portfolio_metrics.get("total_buy_signals", 0) + 
        portfolio_metrics.get("total_sell_signals", 0) + 
        portfolio_metrics.get("total_hold_signals", 0), 1
    )
    
    if weighted_confidence < 0.4:
        return "high"
    elif buy_ratio > 0.7 and weighted_confidence > 0.7:
        return "low"
    else:
        return "medium"
