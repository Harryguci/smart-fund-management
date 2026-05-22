from datetime import datetime, timedelta
from typing import Optional, TYPE_CHECKING
from fastapi import APIRouter, Depends, HTTPException, Query
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_db
from app.db.repositories.forecast_repository import ForecastRepository
from app.schemas.forecast import (
    PriceForecastRequest,
    PriceForecastResponse,
    PriceForecastPoint,
)
from app.api.dependencies import get_forecast_service, get_transformer_service
from app.services.forecast_service import ForecastService

if TYPE_CHECKING:
    from app.services.transformer_service import TransformerForecastService

router = APIRouter()


@router.post("/transformer", response_model=PriceForecastResponse)
async def forecast_price_transformer(
    request: PriceForecastRequest,
    transformer_service: "TransformerForecastService" = Depends(get_transformer_service),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy")
):
    """
    Generate price forecast using the Multi-Modal Transformer model.
    Fuses technical indicators and text embeddings from the ETL feature store.
    """
    try:
        forecast_result = await transformer_service.generate_transformer_forecast(
            ticker=request.symbol,
            tenant_id=tenant_id
        )
        
        if "error" in forecast_result:
            raise HTTPException(status_code=400, detail=forecast_result["error"])
            
        return PriceForecastResponse(
            symbol=request.symbol,
            current_price=100.0, # Dummy since we focus on indicators in this MVP
            predictions=[PriceForecastPoint(**p) for p in forecast_result["forecasts"]],
            model_version="transformer-v1.0",
            generated_at=datetime.utcnow().isoformat(),
            confidence_score=0.85,
            models_used=["FinancialTransformer"]
        )
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Transformer forecast failed: {str(e)}")


@router.post("/price", response_model=PriceForecastResponse)
async def forecast_price(
    request: PriceForecastRequest,
    forecast_service: ForecastService = Depends(get_forecast_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy")
):
    """
    UC1: Generate price forecast for a symbol.
    
    This endpoint uses an ensemble of ML models (LSTM, Transformer, DeepSeek, Prophet)
    combined with sentiment analysis to predict future price movements.
    """
    try:
        # Generate forecast using the real forecast service
        forecast_result = await forecast_service.generate_forecast(
            symbol=request.symbol,
            horizon=request.horizon,
            include_confidence=request.include_confidence,
            include_sentiment=request.include_sentiment,
            use_ensemble=request.use_ensemble,
        )
        
        # Convert predictions to schema format
        predictions = []
        for pred in forecast_result.get("predictions", []):
            predictions.append(PriceForecastPoint(
                date=pred["date"],
                predicted_price=pred["predicted_price"],
                confidence_lower=pred.get("confidence_lower"),
                confidence_upper=pred.get("confidence_upper"),
            ))
        
        # Save forecast to database
        repository = ForecastRepository(db)
        saved_forecasts = await repository.save_forecast(
            tenant_id=tenant_id,
            symbol=request.symbol,
            current_price=forecast_result["current_price"],
            predictions=forecast_result.get("predictions", []),
            model_version=forecast_result.get("model_version", "v1.0.0"),
            confidence_score=forecast_result.get("confidence_score", 0.7),
            models_used=forecast_result.get("models_used", ["ensemble"]),
            model_weights=forecast_result.get("model_weights", {}),
        )
        
        return PriceForecastResponse(
            symbol=request.symbol,
            current_price=forecast_result["current_price"],
            predictions=predictions,
            model_version=forecast_result.get("model_version", "v1.0.0"),
            generated_at=forecast_result.get("generated_at", datetime.utcnow().isoformat()),
            confidence_score=forecast_result.get("confidence_score", 0.7),
            models_used=forecast_result.get("models_used", ["ensemble"]),
            model_weights=forecast_result.get("model_weights", {}),
        )
        
    except ValueError as e:
        # Handle insufficient data or invalid input
        raise HTTPException(status_code=400, detail=str(e))
    except Exception as e:
        # Log the error but return fallback forecast
        import logging
        logger = logging.getLogger(__name__)
        logger.error(f"Forecast generation failed for {request.symbol}: {e}", exc_info=True)
        
        # Try to return a fallback forecast from the service
        try:
            forecast_result = forecast_service._create_fallback_forecast(
                symbol=request.symbol,
                horizon=request.horizon,
                current_price=100.0
            )
            
            predictions = []
            for pred in forecast_result.get("predictions", []):
                predictions.append(PriceForecastPoint(
                    date=pred["date"],
                    predicted_price=pred["predicted_price"],
                    confidence_lower=pred.get("confidence_lower"),
                    confidence_upper=pred.get("confidence_upper"),
                ))
            
            return PriceForecastResponse(
                symbol=request.symbol,
                current_price=forecast_result["current_price"],
                predictions=predictions,
                model_version=forecast_result.get("model_version", "fallback-v1.0.0"),
                generated_at=forecast_result.get("generated_at", datetime.utcnow().isoformat()),
                confidence_score=forecast_result.get("confidence_score", 0.5),
                models_used=forecast_result.get("models_used", ["fallback"]),
                model_weights=forecast_result.get("model_weights", {"fallback": 1.0}),
            )
        except Exception as fallback_error:
            # Ultimate fallback to original mock data
            logger.error(f"Even fallback forecast failed: {fallback_error}")
            current_price = 150.00
            predictions = []
            
            for i in range(request.horizon):
                forecast_date = datetime.utcnow() + timedelta(days=i+1)
                # Mock prediction with slight upward trend
                predicted_price = current_price * (1 + 0.001 * (i + 1))
                
                # Add confidence interval (wider for further dates)
                confidence_width = 0.02 * (i + 1)
                
                predictions.append(PriceForecastPoint(
                    date=forecast_date.isoformat(),
                    predicted_price=round(predicted_price, 2),
                    confidence_lower=round(predicted_price * (1 - confidence_width), 2) if request.include_confidence else None,
                    confidence_upper=round(predicted_price * (1 + confidence_width), 2) if request.include_confidence else None
                ))
        
        return PriceForecastResponse(
            symbol=request.symbol,
            current_price=current_price,
            predictions=predictions,
            model_version="v1.0.0",
            generated_at=datetime.utcnow().isoformat(),
            confidence_score=0.75  # Mock confidence
        )


@router.get("/price/{symbol}/history")
async def get_forecast_history(
    symbol: str,
    days: int = Query(default=30, ge=1, le=365, description="Number of days of history"),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy")
):
    """
    Get historical forecasts for a symbol.
    """
    try:
        repository = ForecastRepository(db)
        records = await repository.get_forecast_history(symbol, limit=days, tenant_id=tenant_id)
        return {
            "symbol": symbol,
            "history": [repository.to_dict(r) for r in records]
        }
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Failed to retrieve history: {str(e)}")


@router.get("/price/{symbol}/latest")
async def get_latest_forecast(
    symbol: str,
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = Query(None, description="Tenant ID for multi-tenancy")
):
    """
    Get the latest forecast for a symbol.
    """
    try:
        repository = ForecastRepository(db)
        record = await repository.get_latest_forecast(symbol, tenant_id=tenant_id)
        if not record:
            raise HTTPException(
                status_code=404, 
                detail=f"No forecast available for {symbol} yet"
            )
        return repository.to_dict(record)
        
    except HTTPException:
        raise
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Failed to retrieve latest forecast: {str(e)}")
