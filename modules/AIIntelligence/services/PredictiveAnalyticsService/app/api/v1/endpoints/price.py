import logging
from typing import List, Optional

from fastapi import APIRouter, Depends, HTTPException, Query
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_feature_store_db
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.schemas.price import PriceForecastRequest, PriceForecastResponse
from app.services.price_forecast_service import PriceForecastService
from app.services.transformer_forecast_service import TransformerForecastService
from app.core.security import UserContext, require_finance_admin
from app.models.tft_model import ModelRegistry

logger = logging.getLogger(__name__)

router = APIRouter()


async def get_forecast_orchestrator(
    db: AsyncSession = Depends(get_feature_store_db)
) -> TransformerForecastService:
    """Dependency: orchestrator with DL + statistical backends."""
    feature_repo = FeatureStoreRepository(db)
    model_registry_repo = ForecastModelRegistry(db)
    statistical_service = PriceForecastService(feature_repo)
    return TransformerForecastService(
        feature_repo=feature_repo,
        model_registry_repo=model_registry_repo,
        statistical_service=statistical_service,
    )


async def get_statistical_service(
    db: AsyncSession = Depends(get_feature_store_db)
) -> PriceForecastService:
    """Dependency: direct statistical service (legacy)."""
    return PriceForecastService(FeatureStoreRepository(db))


@router.get(
    "/forecast/{symbol}",
    response_model=PriceForecastResponse,
    summary="Get price trajectory forecast (auto-selects best model)",
)
async def get_price_forecast(
    symbol: str,
    horizon_days: int = Query(30, ge=1, le=90),
    include_confidence: bool = Query(True),
    force_refresh: bool = Query(False),
    model_type: Optional[str] = Query(
        None,
        description="Force specific model: 'transformer-tft', 'statistical', or None for auto-select",
    ),
    orchestrator: TransformerForecastService = Depends(get_forecast_orchestrator),
    statistical_service: PriceForecastService = Depends(get_statistical_service),
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    UC 2.2.1: Generation of Short/Medium-Term Price Trajectories
    UC 2.2.2: Calculation of Forecast Confidence Intervals

    Auto-selects best model:
    - **transformer-tft** (DL) if trained model available and data sufficient
    - **statistical-v1.1** (geometric random walk) as fallback
    """
    try:
        if model_type == "statistical":
            return await statistical_service.get_price_forecast(
                symbol=symbol,
                horizon_days=horizon_days,
                include_confidence=include_confidence,
                force_refresh=force_refresh,
            )

        # Auto-select: transformer-tft preferred, statistical fallback
        return await orchestrator.get_price_forecast(
            symbol=symbol,
            horizon_days=horizon_days,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
        )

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
    orchestrator: TransformerForecastService = Depends(get_forecast_orchestrator),
    statistical_service: PriceForecastService = Depends(get_statistical_service),
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    Generate price forecast via POST request.
    """
    return await get_price_forecast(
        symbol=request.symbol,
        horizon_days=request.horizon_days,
        include_confidence=request.include_confidence,
        orchestrator=orchestrator,
        statistical_service=statistical_service,
        current_user=current_user,
    )


@router.get(
    "/forecast/models/available",
    response_model=List[str],
    summary="List available forecast model types",
)
async def get_available_forecast_models():
    """
    List all forecast model types currently available for inference.
    """
    available = ["statistical-v1.1"]
    if ModelRegistry.get_latest_version() is not None:
        available.insert(0, "transformer-tft")
    return available