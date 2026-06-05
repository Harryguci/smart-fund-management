import logging
from typing import List, Optional

from fastapi import APIRouter, Depends, HTTPException, Query
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from sqlalchemy.ext.asyncio import AsyncSession

from app.core.security import UserContext, require_finance_admin
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.db.session import get_feature_store_db
from app.models.tft_model import ModelRegistry
from app.core.horizon_tiers import resolve_horizon_days
from app.schemas.price import (
    MultiHorizonForecastResponse,
    PriceForecastRequest,
    PriceForecastResponse,
)
from app.services.boosting_forecast_service import BoostingForecastService
from app.services.price_forecast_service import PriceForecastService
from app.services.sarima_forecast_service import SarimaForecastService
from app.services.transformer_forecast_service import TransformerForecastService

logger = logging.getLogger(__name__)

router = APIRouter()
_bearer_scheme = HTTPBearer(auto_error=False)


async def get_forecast_orchestrator(
    db: AsyncSession = Depends(get_feature_store_db),
) -> TransformerForecastService:
    """Dependency: orchestrator with deep learning + tabular models."""
    feature_repo = FeatureStoreRepository(db)
    model_registry_repo = ForecastModelRegistry(db)
    statistical_service = PriceForecastService(feature_repo)
    boosting_service = BoostingForecastService(feature_repo)
    return TransformerForecastService(
        feature_repo=feature_repo,
        model_registry_repo=model_registry_repo,
        statistical_service=statistical_service,
        boosting_service=boosting_service,
    )


async def get_statistical_service(
    db: AsyncSession = Depends(get_feature_store_db),
) -> PriceForecastService:
    """Dependency: direct statistical forecast service."""
    return PriceForecastService(FeatureStoreRepository(db))


async def get_sarima_dependency(
    db: AsyncSession = Depends(get_feature_store_db),
) -> SarimaForecastService:
    """Dependency: direct SARIMA forecast service."""
    return SarimaForecastService(FeatureStoreRepository(db))


async def get_boosting_dependency(
    db: AsyncSession = Depends(get_feature_store_db),
) -> BoostingForecastService:
    """Dependency: direct boosting forecast service."""
    return BoostingForecastService(FeatureStoreRepository(db))


@router.get(
    "/forecast/{symbol}/multi",
    response_model=MultiHorizonForecastResponse,
    summary="Get multi-horizon price forecasts (short/medium/long)",
)
async def get_multi_horizon_forecast(
    symbol: str,
    include_confidence: bool = Query(True),
    force_refresh: bool = Query(False),
    orchestrator: TransformerForecastService = Depends(get_forecast_orchestrator),
    current_user: UserContext = Depends(require_finance_admin),
    credentials: HTTPAuthorizationCredentials | None = Depends(_bearer_scheme),
):
    """Generate forecasts for short (7d), medium (30d), and long (90d) tiers."""
    bearer_token = credentials.credentials if credentials else None
    try:
        return await orchestrator.get_multi_horizon_forecast(
            symbol=symbol,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
            bearer_token=bearer_token,
        )
    except Exception as e:
        logger.error("Unable to create multi-horizon forecast for %s: %s", symbol, e, exc_info=True)
        raise HTTPException(status_code=500, detail=f"Unable to create forecast: {str(e)}")


@router.get(
    "/forecast/{symbol}",
    response_model=PriceForecastResponse,
    summary="Get price forecast (auto-select best model)",
)
async def get_price_forecast(
    symbol: str,
    horizon_days: int = Query(30, ge=1, le=90),
    horizon_tier: Optional[str] = Query(
        None,
        description="short (7d), medium (30d), or long (90d); overrides horizon_days when set",
    ),
    include_confidence: bool = Query(True),
    force_refresh: bool = Query(False),
    model_type: Optional[str] = Query(
        None,
        description="Force a specific model: transformer-tft, boosting, sarima, statistical, or None for auto",
    ),
    orchestrator: TransformerForecastService = Depends(get_forecast_orchestrator),
    boosting_service: BoostingForecastService = Depends(get_boosting_dependency),
    statistical_service: PriceForecastService = Depends(get_statistical_service),
    sarima_service: SarimaForecastService = Depends(get_sarima_dependency),
    current_user: UserContext = Depends(require_finance_admin),
    credentials: HTTPAuthorizationCredentials | None = Depends(_bearer_scheme),
):
    """Generate a forecast over short or medium horizon."""
    bearer_token = credentials.credentials if credentials else None
    resolved_days = resolve_horizon_days(horizon_tier=horizon_tier, horizon_days=horizon_days)
    tier = horizon_tier.strip().lower() if horizon_tier else None
    try:
        if model_type == "statistical":
            return await statistical_service.get_price_forecast(
                symbol=symbol,
                horizon_days=resolved_days,
                horizon_tier=tier,
                include_confidence=include_confidence,
                force_refresh=force_refresh,
                bearer_token=bearer_token,
            )

        if model_type == "boosting":
            return await boosting_service.get_price_forecast(
                symbol=symbol,
                horizon_days=resolved_days,
                horizon_tier=tier,
                include_confidence=include_confidence,
                force_refresh=force_refresh,
                bearer_token=bearer_token,
            )

        if model_type == "sarima":
            return await sarima_service.get_price_forecast(
                symbol=symbol,
                horizon_days=resolved_days,
                horizon_tier=tier,
                include_confidence=include_confidence,
                force_refresh=force_refresh,
                bearer_token=bearer_token,
            )

        return await orchestrator.get_price_forecast(
            symbol=symbol,
            horizon_days=resolved_days,
            horizon_tier=tier,
            include_confidence=include_confidence,
            force_refresh=force_refresh,
            bearer_token=bearer_token,
        )

    except Exception as e:
        logger.error("Unable to create forecast for %s: %s", symbol, e, exc_info=True)
        raise HTTPException(status_code=500, detail=f"Unable to create forecast: {str(e)}")


@router.post(
    "/forecast",
    response_model=PriceForecastResponse,
    summary="Get price forecast (POST)",
)
async def post_price_forecast(
    request: PriceForecastRequest,
    orchestrator: TransformerForecastService = Depends(get_forecast_orchestrator),
    boosting_service: BoostingForecastService = Depends(get_boosting_dependency),
    statistical_service: PriceForecastService = Depends(get_statistical_service),
    sarima_service: SarimaForecastService = Depends(get_sarima_dependency),
    current_user: UserContext = Depends(require_finance_admin),
):
    """Create a price forecast via POST."""
    resolved = resolve_horizon_days(
        horizon_tier=request.horizon_tier,
        horizon_days=request.horizon_days,
    )
    tier = request.horizon_tier
    return await get_price_forecast(
        symbol=request.symbol,
        horizon_days=resolved,
        horizon_tier=tier,
        include_confidence=request.include_confidence,
        orchestrator=orchestrator,
        boosting_service=boosting_service,
        statistical_service=statistical_service,
        sarima_service=sarima_service,
        current_user=current_user,
    )


@router.get(
    "/forecast/models/available",
    response_model=List[str],
    summary="List available forecast model types",
)
async def get_available_forecast_models():
    """List available forecast model types."""
    available = ["boosting", "sarima-v1.0", "statistical-v1.1"]
    if ModelRegistry.get_latest_version() is not None:
        available.insert(0, "transformer-tft")
    return available


@router.get(
    "/forecast/{symbol}/export",
    summary="Export forecast as CSV",
)
async def export_forecast_csv(
    symbol: str,
    horizon_days: int = Query(30, ge=1, le=90),
    model_type: Optional[str] = Query(None),
    format: str = Query("csv"),
    orchestrator: TransformerForecastService = Depends(get_forecast_orchestrator),
    boosting_service: BoostingForecastService = Depends(get_boosting_dependency),
    statistical_service: PriceForecastService = Depends(get_statistical_service),
    sarima_service: SarimaForecastService = Depends(get_sarima_dependency),
):
    """Export the forecast as CSV."""
    from fastapi.responses import Response

    try:
        if model_type == "statistical":
            forecast = await statistical_service.get_price_forecast(
                symbol=symbol,
                horizon_days=horizon_days,
            )
        elif model_type == "boosting":
            forecast = await boosting_service.get_price_forecast(
                symbol=symbol,
                horizon_days=horizon_days,
            )
        elif model_type == "sarima":
            forecast = await sarima_service.get_price_forecast(
                symbol=symbol,
                horizon_days=horizon_days,
            )
        else:
            forecast = await orchestrator.get_price_forecast(
                symbol=symbol,
                horizon_days=horizon_days,
            )
    except Exception as e:
        logger.error("Unable to export forecast CSV for %s: %s", symbol, e)
        raise HTTPException(status_code=500, detail=f"Unable to create forecast: {str(e)}")

    lines = ["thoi_gian,gia_du_bao,can_duoi_do_tin_cay,can_tren_do_tin_cay,phien_ban_mo_hinh,gia_hien_tai"]
    for p in forecast.points:
        lines.append(
            f"{p.timestamp},{p.predicted_price},"
            f"{p.confidence_lower or ''},{p.confidence_upper or ''},"
            f"{forecast.model_version},{forecast.current_price}"
        )

    csv_content = "\n".join(lines)
    return Response(
        content=csv_content,
        media_type="text/csv",
        headers={
            "Content-Disposition": f"attachment; filename={symbol}_du_bao_gia_{horizon_days}ngay.csv"
        },
    )
