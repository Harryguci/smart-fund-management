"""Shared dependency factories for API endpoints and background jobs."""

from __future__ import annotations

from typing import Optional, TYPE_CHECKING

from fastapi import Depends
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_repository import ForecastRepository
from app.db.session import get_db, get_etl_db
from app.integrations.market_data_client import MarketDataClient
from app.integrations.rag_client import RAGClient
from app.ml.ensemble_forecaster import EnsembleForecaster
from app.services.forecast_service import ForecastService
from app.services.valuation_service import ValuationService
from app.core.config import settings

if TYPE_CHECKING:
    from app.services.transformer_service import TransformerForecastService

_ensemble_forecaster: Optional[EnsembleForecaster] = None


def get_ensemble_forecaster() -> EnsembleForecaster:
    """Singleton factory for EnsembleForecaster."""
    global _ensemble_forecaster
    if _ensemble_forecaster is None:
        _ensemble_forecaster = EnsembleForecaster(device=settings.DEVICE)
        _ensemble_forecaster.initialize_models()
    return _ensemble_forecaster


def get_forecast_service() -> ForecastService:
    """Dependency factory for ForecastService."""
    forecaster = get_ensemble_forecaster()
    return ForecastService(forecaster=forecaster)


async def get_transformer_service(
    db: AsyncSession = Depends(get_db),
    etl_db: AsyncSession = Depends(get_etl_db),
) -> TransformerForecastService:
    """Dependency factory for TransformerForecastService."""
    from app.services.transformer_service import TransformerForecastService

    feature_store = FeatureStoreRepository(etl_db)
    forecast_repo = ForecastRepository(db)
    return TransformerForecastService(
        feature_store=feature_store,
        forecast_repo=forecast_repo,
        device=settings.DEVICE,
    )


async def get_valuation_service() -> ValuationService:
    """Dependency factory for ValuationService."""
    market_client = MarketDataClient()
    rag_client = RAGClient()
    return ValuationService(market_client, rag_client)
