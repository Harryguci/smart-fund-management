from datetime import datetime
from typing import Dict, List, Optional
import logging
from fastapi import APIRouter, Depends, HTTPException, Query
from sqlalchemy.ext.asyncio import AsyncSession

from app.api.dependencies import get_forecast_service, get_valuation_service
from app.db.session import get_db
from app.db.repositories.recommendation_repository import RecommendationRepository
from app.db.repositories.recommendation_run_repository import RecommendationRunRepository
from app.db.repositories.recommendation_settings_repository import RecommendationSettingsRepository
from app.services.recommendation_batch_service import RecommendationBatchService
from app.services.forecast_service import ForecastService
from app.services.valuation_service import ValuationService
from app.services.recommendation_service import RecommendationService
from app.integrations.sentiment_client import SentimentClient
from app.integrations.market_data_client import MarketDataClient
from app.workers.tasks_recommendations import execute_run_task
from app.workers.celery_app import celery_app
from app.schemas.forecast import (
    RecommendationResponse,
    RecommendationFrontend,
    RecommendationHistoryItemFrontend,
    RecommendationHistoryResponseFrontend,
    RecommendationRunRequestFrontend,
    RecommendationRunResponseFrontend,
    RecommendationSettingsFrontend,
)

router = APIRouter()
logger = logging.getLogger(__name__)


def _map_settings_frontend(data: dict) -> RecommendationSettingsFrontend:
    return RecommendationSettingsFrontend(
        isEnabled=data["is_enabled"],
        schedulerEnabled=data["scheduler_enabled"],
        schedulerCron=data["scheduler_cron"],
        schedulerTimezone=data["scheduler_timezone"],
        universeSymbols=data.get("universe_symbols", []),
        forecastHorizonDays=data["forecast_horizon_days"],
        sentimentLookbackDays=data["sentiment_lookback_days"],
        minConfidenceThreshold=data["min_confidence_threshold"],
        buyUpsideThresholdPct=data["buy_upside_threshold_pct"],
        sellDownsideThresholdPct=data["sell_downside_threshold_pct"],
        strongBuyUpsideThresholdPct=data["strong_buy_upside_threshold_pct"],
        strongSellDownsideThresholdPct=data["strong_sell_downside_threshold_pct"],
        positiveForecastThresholdPct=data["positive_forecast_threshold_pct"],
        negativeForecastThresholdPct=data["negative_forecast_threshold_pct"],
        stopLossPct=data["stop_loss_pct"],
        takeProfitPct=data["take_profit_pct"],
        recommendationExpiryDays=data["recommendation_expiry_days"],
        maxPortfolioWeightForBuy=data["max_portfolio_weight_for_buy"],
        allowHoldRecommendations=data["allow_hold_recommendations"],
    )


def _map_run_frontend(data: dict) -> RecommendationRunResponseFrontend:
    return RecommendationRunResponseFrontend(
        id=data["id"],
        tenantId=data["tenant_id"],
        triggerType=data["trigger_type"],
        status=data["status"],
        symbols=data.get("symbols", []),
        generatedCount=data.get("generated_count", 0),
        errorText=data.get("error_text"),
        createdAt=data.get("created_at"),
        startedAt=data.get("started_at"),
        completedAt=data.get("completed_at"),
    )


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

@router.get("/admin/settings", response_model=RecommendationSettingsFrontend)
async def get_recommendation_settings(
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    repository = RecommendationSettingsRepository(db)
    settings_obj = await repository.get_settings(tenant_id=tenant_id)
    return _map_settings_frontend(repository.to_dict(settings_obj))


@router.put("/admin/settings", response_model=RecommendationSettingsFrontend)
async def update_recommendation_settings(
    payload: RecommendationSettingsFrontend,
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    repository = RecommendationSettingsRepository(db)
    settings_obj = await repository.upsert_settings(
        payload={
            "is_enabled": payload.isEnabled,
            "scheduler_enabled": payload.schedulerEnabled,
            "scheduler_cron": payload.schedulerCron,
            "scheduler_timezone": payload.schedulerTimezone,
            "universe_symbols_json": payload.universeSymbols,
            "forecast_horizon_days": payload.forecastHorizonDays,
            "sentiment_lookback_days": payload.sentimentLookbackDays,
            "min_confidence_threshold": payload.minConfidenceThreshold,
            "buy_upside_threshold_pct": payload.buyUpsideThresholdPct,
            "sell_downside_threshold_pct": payload.sellDownsideThresholdPct,
            "strong_buy_upside_threshold_pct": payload.strongBuyUpsideThresholdPct,
            "strong_sell_downside_threshold_pct": payload.strongSellDownsideThresholdPct,
            "positive_forecast_threshold_pct": payload.positiveForecastThresholdPct,
            "negative_forecast_threshold_pct": payload.negativeForecastThresholdPct,
            "stop_loss_pct": payload.stopLossPct,
            "take_profit_pct": payload.takeProfitPct,
            "recommendation_expiry_days": payload.recommendationExpiryDays,
            "max_portfolio_weight_for_buy": payload.maxPortfolioWeightForBuy,
            "allow_hold_recommendations": payload.allowHoldRecommendations,
        },
        tenant_id=tenant_id,
    )
    return _map_settings_frontend(repository.to_dict(settings_obj))


@router.post("/admin/runs/execute")
async def execute_recommendation_run(
    payload: RecommendationRunRequestFrontend,
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    try:
        batch_service = RecommendationBatchService(db)
        result = await batch_service.execute_run(
            tenant_id=tenant_id,
            symbols=payload.symbols,
            trigger_type=payload.triggerType,
        )
        return {
            "run": _map_run_frontend(result["run"]),
            "recommendations": [
                RecommendationFrontend(
                    symbol=item["symbol"],
                    recommendation=item["recommendation"],
                    confidence=item["confidence"],
                    targetPrice=item["target_price"],
                    stopLoss=item.get("stop_loss_price"),
                    takeProfit=item.get("take_profit_price"),
                    reasoning=item["reasoning"],
                    riskFactors=item.get("risk_factors", []),
                    timeHorizon=item.get("time_horizon", 30),
                    generatedAt=item["generated_at"],
                )
                for item in result["recommendations"]
            ],
        }
    except Exception as exc:
        raise HTTPException(status_code=500, detail=f"Recommendation run failed: {str(exc)}")


@router.post("/admin/runs/queue")
async def queue_recommendation_run(
    payload: RecommendationRunRequestFrontend,
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    settings_repository = RecommendationSettingsRepository(db)
    settings_data = settings_repository.to_dict(await settings_repository.get_settings(tenant_id=tenant_id))
    if not settings_data["is_enabled"]:
        raise HTTPException(status_code=400, detail="Recommendation generation is disabled in settings")

    task = execute_run_task.delay(
        tenant_id=tenant_id,
        symbols=payload.symbols or None,
        trigger_type=payload.triggerType,
    )
    return {
        "taskId": task.id,
        "status": "queued",
        "tenantId": tenant_id,
        "symbols": payload.symbols,
    }


@router.get("/admin/runs/tasks/{task_id}")
async def get_recommendation_run_task_status(task_id: str):
    result = celery_app.AsyncResult(task_id)
    response = {
        "taskId": task_id,
        "state": result.state,
    }
    if result.ready():
        response["result"] = result.result
    return response


@router.get("/admin/runs")
async def list_recommendation_runs(
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
    limit: int = Query(default=20, ge=1, le=100),
):
    repository = RecommendationRunRepository(db)
    runs = await repository.list_runs(tenant_id=tenant_id, limit=limit)
    return {"runs": [_map_run_frontend(repository.to_dict(run)) for run in runs]}


@router.get("/active")
async def get_active_recommendations(
    symbols: Optional[List[str]] = Query(default=None),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    repository = RecommendationRepository(db)
    records = await repository.get_active_recommendations(symbols=symbols, tenant_id=tenant_id)
    return {"recommendations": [repository.to_dict(record) for record in records]}


@router.get("/{symbol}", response_model=RecommendationResponse)
async def get_recommendation(
    symbol: str,
    portfolio_weight: Optional[float] = None,
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    """
    UC4: Get AI-generated trade recommendation.
    
    This endpoint combines price forecasts, fair value analysis, and sentiment
    to generate a comprehensive trade recommendation with confidence scoring.
    """
    try:
        settings_repository = RecommendationSettingsRepository(db)
        recommendation_repository = RecommendationRepository(db)
        settings_data = settings_repository.to_dict(await settings_repository.get_settings(tenant_id=tenant_id))

        recommendation_data = await recommendation_service.generate_recommendation(
            symbol=symbol,
            portfolio_weight=portfolio_weight,
            settings=settings_data,
        )

        await recommendation_repository.save_recommendation(
            tenant_id=tenant_id,
            symbol=symbol,
            recommendation=recommendation_data["recommendation"],
            confidence_score=recommendation_data["confidence"],
            current_price=recommendation_data["current_price"],
            target_price=recommendation_data["target_price"],
            stop_loss_price=recommendation_data.get("stop_loss_price"),
            take_profit_price=recommendation_data.get("take_profit_price"),
            reasoning_text=recommendation_data["reasoning"],
            risk_factors=recommendation_data.get("risk_factors", []),
            time_horizon=recommendation_data.get("time_horizon", 30),
            sentiment_score=recommendation_data.get("signal_analysis", {}).get("sentiment_score"),
            signal_analysis=recommendation_data.get("signal_analysis"),
            data_sources=recommendation_data.get("data_sources"),
            portfolio_weight=portfolio_weight,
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
        logger.exception("get_recommendation failed for symbol=%s", symbol)
        raise HTTPException(
            status_code=500,
            detail=f"Recommendation generation failed ({type(e).__name__}): {str(e)}",
        )


@router.get("/{symbol}/frontend", response_model=RecommendationFrontend)
async def get_recommendation_frontend(
    symbol: str,
    portfolio_weight: Optional[float] = None,
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    """
    Frontend-aligned recommendation endpoint.
    
    Returns recommendation in camelCase format matching TypeScript interfaces.
    """
    try:
        settings_repository = RecommendationSettingsRepository(db)
        recommendation_repository = RecommendationRepository(db)
        settings_data = settings_repository.to_dict(await settings_repository.get_settings(tenant_id=tenant_id))

        recommendation_data = await recommendation_service.generate_recommendation(
            symbol=symbol,
            portfolio_weight=portfolio_weight,
            settings=settings_data,
        )

        await recommendation_repository.save_recommendation(
            tenant_id=tenant_id,
            symbol=symbol,
            recommendation=recommendation_data["recommendation"],
            confidence_score=recommendation_data["confidence"],
            current_price=recommendation_data["current_price"],
            target_price=recommendation_data["target_price"],
            stop_loss_price=recommendation_data.get("stop_loss_price"),
            take_profit_price=recommendation_data.get("take_profit_price"),
            reasoning_text=recommendation_data["reasoning"],
            risk_factors=recommendation_data.get("risk_factors", []),
            time_horizon=recommendation_data.get("time_horizon", 30),
            sentiment_score=recommendation_data.get("signal_analysis", {}).get("sentiment_score"),
            signal_analysis=recommendation_data.get("signal_analysis"),
            data_sources=recommendation_data.get("data_sources"),
            portfolio_weight=portfolio_weight,
        )
        
        # Map to frontend schema
        return RecommendationFrontend(
            symbol=recommendation_data["symbol"],
            recommendation=recommendation_data["recommendation"],
            confidence=recommendation_data["confidence"],
            targetPrice=recommendation_data["target_price"],
            stopLoss=recommendation_data.get("stop_loss_price"),
            takeProfit=recommendation_data.get("take_profit_price"),
            reasoning=recommendation_data["reasoning"],
            riskFactors=recommendation_data.get("risk_factors", []),
            timeHorizon=recommendation_data.get("time_horizon", 30),
            generatedAt=recommendation_data["generated_at"]
        )
        
    except Exception as e:
        logger.exception("get_recommendation_frontend failed for symbol=%s", symbol)
        raise HTTPException(
            status_code=500,
            detail=f"Recommendation generation failed ({type(e).__name__}): {str(e)}",
        )


@router.post("/portfolio")
async def get_portfolio_recommendations(
    portfolio: Dict[str, float],
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    """
    Get recommendations for all holdings in a portfolio.
    
    Args:
        portfolio: Dictionary of symbol: weight pairs
    """
    try:
        settings_repository = RecommendationSettingsRepository(db)
        settings_data = settings_repository.to_dict(await settings_repository.get_settings(tenant_id=tenant_id))
        portfolio_result = await recommendation_service.generate_portfolio_recommendations(
            portfolio=portfolio,
            settings=settings_data,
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
        logger.exception("get_portfolio_recommendations failed")
        raise HTTPException(
            status_code=500,
            detail=f"Portfolio analysis failed ({type(e).__name__}): {str(e)}",
        )


@router.post("/portfolio/frontend")
async def get_portfolio_recommendations_frontend(
    portfolio: Dict[str, float],
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    """
    Frontend-aligned portfolio recommendations endpoint.
    """
    try:
        settings_repository = RecommendationSettingsRepository(db)
        settings_data = settings_repository.to_dict(await settings_repository.get_settings(tenant_id=tenant_id))
        portfolio_result = await recommendation_service.generate_portfolio_recommendations(
            portfolio=portfolio,
            settings=settings_data,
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
                "takeProfit": rec.get("take_profit_price"),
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
        logger.exception("get_portfolio_recommendations_frontend failed")
        raise HTTPException(
            status_code=500,
            detail=f"Portfolio analysis failed ({type(e).__name__}): {str(e)}",
        )


@router.get("/{symbol}/history", response_model=RecommendationHistoryResponseFrontend)
async def get_recommendation_history(
    symbol: str,
    days: int = Query(default=30, ge=1, le=365),
    recommendation_service: RecommendationService = Depends(get_recommendation_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy"),
):
    """
    Get historical recommendations for a symbol.
    """
    try:
        repository = RecommendationRepository(db)
        records = await repository.get_recommendation_history(symbol, limit=days, tenant_id=tenant_id)
        current_market_price: Optional[float]
        try:
            current_market_price = await recommendation_service._get_current_price(symbol)
        except Exception as exc:
            logger.warning("Failed to fetch current market price for recommendation history %s: %s", symbol, exc)
            current_market_price = None

        history: List[RecommendationHistoryItemFrontend] = []
        for record in records:
            try:
                history.append(
                    RecommendationHistoryItemFrontend(
                        **repository.to_dict(record, current_market_price=current_market_price)
                    )
                )
            except Exception as exc:
                logger.warning(
                    "Skipping malformed recommendation history row for %s (record id=%s): %s",
                    symbol,
                    getattr(record, "id", None),
                    exc,
                )
        return RecommendationHistoryResponseFrontend(
            symbol=symbol.upper(),
            currentMarketPrice=current_market_price,
            history=history,
        )
        
    except Exception as e:
        logger.exception("get_recommendation_history failed for symbol=%s", symbol)
        raise HTTPException(
            status_code=500,
            detail=f"Failed to retrieve history ({type(e).__name__}): {str(e)}",
        )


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
