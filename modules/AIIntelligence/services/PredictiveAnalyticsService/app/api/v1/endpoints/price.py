import logging
from fastapi import APIRouter, Depends, HTTPException, Query
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_feature_store_db
from app.db.repositories.feature_store import FeatureStoreRepository
from app.schemas.price import PriceForecastRequest, PriceForecastResponse
from app.services.price_forecast_service import PriceForecastService
from app.core.security import UserContext, require_finance_admin

logger = logging.getLogger(__name__)

router = APIRouter()

async def get_price_forecast_service(
    db: AsyncSession = Depends(get_feature_store_db)
) -> PriceForecastService:
    repository = FeatureStoreRepository(db)
    return PriceForecastService(repository)

@router.get(
    "/forecast/{symbol}",
    response_model=PriceForecastResponse,
    summary="Get price trajectory forecast",
)
async def get_price_forecast(
    symbol: str,
    horizon_days: int = Query(30, ge=1, le=90),
    include_confidence: bool = Query(True),
    service: PriceForecastService = Depends(get_price_forecast_service),
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    UC 2.2.1: Generation of Short/Medium-Term Price Trajectories
    UC 2.2.2: Calculation of Forecast Confidence Intervals
    """
    try:
        forecast = await service.get_price_forecast(
            symbol=symbol,
            horizon_days=horizon_days,
            include_confidence=include_confidence
        )
        return forecast
    except Exception as e:
        logger.error("Forecast generation failed for %s: %s", symbol, e, exc_info=True)
        raise HTTPException(status_code=500, detail=f"Failed to generate forecast: {str(e)}")

@router.post(
    "/forecast",
    response_model=PriceForecastResponse,
    summary="Generate price trajectory forecast (POST)",
)
async def post_price_forecast(
    request: PriceForecastRequest,
    service: PriceForecastService = Depends(get_price_forecast_service),
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    Generate price forecast via POST request.
    """
    return await get_price_forecast(
        symbol=request.symbol,
        horizon_days=request.horizon_days,
        include_confidence=request.include_confidence,
        service=service,
        current_user=current_user
    )
