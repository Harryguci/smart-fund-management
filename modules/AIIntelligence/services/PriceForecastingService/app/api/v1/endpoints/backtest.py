"""
Backtesting & Model Evaluation Endpoints.

Provides:
- POST /backtest/run — Run walk-forward backtesting for a symbol
- POST /backtest/evaluate — Evaluate existing forecast against observed prices
- GET  /backtest/metrics/{symbol} — Get latest model performance metrics
"""

import logging
from datetime import datetime
from typing import Optional, List

import numpy as np
from fastapi import APIRouter, Depends, HTTPException, Query
from pydantic import BaseModel, Field
from sqlalchemy.ext.asyncio import AsyncSession

from app.api.dependencies import get_forecast_service
from app.db.session import get_db
from app.db.repositories.forecast_repository import ForecastRepository
from app.services.forecast_service import ForecastService
from app.ml.model_evaluator import ModelEvaluator, BacktestResult, run_model_evaluation
from app.integrations.market_data_client import MarketDataClient

logger = logging.getLogger(__name__)

router = APIRouter()


class BacktestRequest(BaseModel):
    """Request to run a backtest."""
    symbol: str = Field(..., description="Stock ticker symbol (e.g., AAPL, VNINDEX)")
    horizon: int = Field(default=5, ge=1, le=30, description="Forecast horizon in days")
    window_size: int = Field(default=60, ge=30, le=365, description="Training window size")
    step_size: int = Field(default=5, ge=1, le=30, description="Walk-forward step size")
    include_models: Optional[List[str]] = Field(
        default=None,
        description="Models to evaluate (default: ['prophet']). Options: lstm, transformer, deepseek, prophet"
    )


class BacktestMetrics(BaseModel):
    """Individual model metrics."""
    mae: float
    rmse: float
    mape: float
    directional_accuracy: float
    theils_u: float
    performance_score: float
    num_predictions: int


class BacktestResponse(BaseModel):
    """Response from a backtest run."""
    symbol: str
    horizon: int
    evaluated_at: str
    models: dict = Field(default_factory=dict, description="Model name → metrics")


class ForecastEvaluationRequest(BaseModel):
    """Request to evaluate an existing forecast."""
    symbol: str = Field(..., description="Stock ticker symbol")
    forecast_id: Optional[int] = Field(None, description="Specific forecast ID to evaluate")
    days_ago: Optional[int] = Field(None, ge=1, le=30, description="Evaluate forecast from N days ago")


class ForecastEvaluationResponse(BaseModel):
    """Response from forecast evaluation."""
    symbol: str
    forecast_generated_at: Optional[str] = None
    compared_against_days: int
    metrics: BacktestMetrics
    verdict: str = Field(..., description="Evaluation verdict")


class ModelWeightsResponse(BaseModel):
    """Current model weights in the ensemble."""
    weights: dict
    performance: dict
    last_updated: Optional[str] = None


@router.post("/run", response_model=BacktestResponse)
async def run_backtest(
    request: BacktestRequest,
    forecast_service: ForecastService = Depends(get_forecast_service),
):
    """
    Run walk-forward backtesting for a symbol.

    Evaluates model performance by simulating forecasts on historical data
    and comparing against actual outcomes. Useful for:
    - Validating model accuracy before deploying
    - Calibrating ensemble weights
    - Comparing model versions
    """
    try:
        # Fetch historical data
        market_client = MarketDataClient()
        raw_history = await market_client.get_historical_data(request.symbol, days=365)
        historical_np = forecast_service._to_numpy(raw_history)

        if len(historical_np) < request.window_size + request.horizon:
            raise HTTPException(
                status_code=400,
                detail=f"Insufficient historical data. Need at least {request.window_size + request.horizon} "
                       f"bars, got {len(historical_np)}."
            )

        # Run evaluation
        forecaster = forecast_service.forecaster
        results = await run_model_evaluation(
            forecaster=forecaster,
            symbol=request.symbol,
            historical_data=historical_np,
            horizon=request.horizon
        )

        return BacktestResponse(
            symbol=request.symbol,
            horizon=request.horizon,
            evaluated_at=datetime.utcnow().isoformat(),
            models=results
        )

    except HTTPException:
        raise
    except Exception as e:
        logger.error(f"Backtest failed for {request.symbol}: {e}", exc_info=True)
        raise HTTPException(status_code=500, detail=f"Backtest failed: {str(e)}")


@router.post("/evaluate", response_model=ForecastEvaluationResponse)
async def evaluate_forecast(
    request: ForecastEvaluationRequest,
    db: AsyncSession = Depends(get_db),
    forecast_service: ForecastService = Depends(get_forecast_service),
):
    """
    Evaluate an existing forecast against actual observed prices.

    Retrieves a stored forecast and compares its predictions with real market data
    to compute accuracy metrics.
    """
    try:
        repository = ForecastRepository(db)

        # Get the forecast to evaluate
        if request.forecast_id:
            # TODO: Add get_forecast_by_id to repository
            record = await repository.get_latest_forecast(request.symbol)
        elif request.days_ago:
            # Get historical forecast from N days ago
            records = await repository.get_forecast_history(
                request.symbol,
                limit=request.days_ago,
                tenant_id=None
            )
            if not records:
                raise HTTPException(
                    status_code=404,
                    detail=f"No forecast found for {request.symbol} from {request.days_ago} days ago"
                )
            record = records[-1]  # Oldest in the range
        else:
            record = await repository.get_latest_forecast(request.symbol)

        if not record:
            raise HTTPException(
                status_code=404,
                detail=f"No forecast available for {request.symbol}"
            )

        # Fetch actual prices for comparison period
        forecast_dict = repository.to_dict(record)
        predictions = forecast_dict.get('predictions', [])
        if not predictions:
            raise HTTPException(status_code=400, detail="Forecast contains no predictions")

        comparison_days = len(predictions)

        # Get actual market data for the forecast period
        market_client = MarketDataClient()
        actual_data = await market_client.get_historical_data(request.symbol, days=comparison_days + 5)
        actual_np = forecast_service._to_numpy(actual_data)

        if len(actual_np) < comparison_days:
            raise HTTPException(
                status_code=400,
                detail=f"Insufficient actual data for comparison. Need {comparison_days} bars, "
                       f"got {len(actual_np)}."
            )

        # Extract actual closing prices for the forecast horizon
        actual_prices = actual_np[-comparison_days:, 3].flatten().tolist() if len(actual_np.shape) > 1 else actual_np.flatten().tolist()

        # Compute metrics
        metrics = ModelEvaluator.evaluate_forecast_accuracy(predictions, actual_prices)
        performance_score = ModelEvaluator.calculate_performance_score(metrics)

        # Determine verdict
        if metrics.get('directional_accuracy', 0) >= 70:
            verdict = "GOOD — Forecast direction was accurate most of the time"
        elif metrics.get('directional_accuracy', 0) >= 55:
            verdict = "ADEQUATE — Forecast had moderate directional accuracy"
        else:
            verdict = "POOR — Forecast direction was frequently wrong"

        return ForecastEvaluationResponse(
            symbol=request.symbol,
            forecast_generated_at=forecast_dict.get('generated_at'),
            compared_against_days=comparison_days,
            metrics=BacktestMetrics(
                mae=metrics['mae'],
                rmse=metrics['rmse'],
                mape=metrics['mape'],
                directional_accuracy=metrics['directional_accuracy'],
                theils_u=metrics['theils_u'],
                performance_score=performance_score,
                num_predictions=metrics['count']
            ),
            verdict=verdict
        )

    except HTTPException:
        raise
    except Exception as e:
        logger.error(f"Forecast evaluation failed for {request.symbol}: {e}", exc_info=True)
        raise HTTPException(status_code=500, detail=f"Evaluation failed: {str(e)}")


@router.get("/weights", response_model=ModelWeightsResponse)
async def get_model_weights(
    forecast_service: ForecastService = Depends(get_forecast_service),
):
    """
    Get the current ensemble model weights and performance scores.

    Returns the adaptive weights used by the ensemble forecaster,
    along with each model's tracked performance.
    """
    forecaster = forecast_service.forecaster

    # Get current adaptive weights
    adaptive_weights = forecaster._calculate_adaptive_weights()

    return ModelWeightsResponse(
        weights=adaptive_weights,
        performance={
            name: {
                'accuracy': perf['accuracy'],
                'last_updated': perf['last_updated'].isoformat()
            }
            for name, perf in forecaster.model_performance.items()
        },
        last_updated=datetime.utcnow().isoformat()
    )
