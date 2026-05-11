"""Admin API endpoints for DL model training management."""

import logging
from typing import List, Optional

from fastapi import APIRouter, Depends, HTTPException
from pydantic import BaseModel, Field
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_feature_store_db
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.services.train_service import TrainingService
from app.models.tft_model import ModelRegistry

logger = logging.getLogger(__name__)

router = APIRouter(prefix="/train", tags=["training"])


# ──────────────────────────────────────────────
#  Schemas
# ──────────────────────────────────────────────


class TrainRequest(BaseModel):
    symbols: Optional[List[str]] = Field(
        None,
        description="List of symbols to train on. None = all active symbols.",
    )
    force_retrain: bool = False
    model_type: str = "transformer-tft"


class TrainStatusResponse(BaseModel):
    is_training: bool
    status: str = "idle"
    model_version: Optional[str] = None
    started_at: Optional[str] = None
    symbols_count: int = 0
    symbols_qualified: int = 0
    train_samples: int = 0
    val_samples: int = 0
    test_samples: int = 0
    val_metrics: Optional[dict] = None
    training_duration_seconds: Optional[float] = None
    error: Optional[str] = None
    checkpoint_path: Optional[str] = None


class ModelInfoResponse(BaseModel):
    version: str
    model_type: str
    checkpoint_path: str
    symbols_trained: List[str]
    val_metrics: Optional[dict] = None
    created_at: str
    status: str


class ModelsListResponse(BaseModel):
    models: List[ModelInfoResponse]
    total: int


# ──────────────────────────────────────────────
#  Dependency
# ──────────────────────────────────────────────


async def get_training_service(
    db: AsyncSession = Depends(get_feature_store_db),
) -> TrainingService:
    return TrainingService(db_session=db)


# ──────────────────────────────────────────────
#  Endpoints
# ──────────────────────────────────────────────


@router.post("/start", response_model=TrainStatusResponse)
async def start_training(
    request: TrainRequest,
    training_service: TrainingService = Depends(get_training_service),
):
    """
    Start a new training run for the transformer forecast model.

    - **symbols**: Optional list of symbols. If omitted, all active symbols are used.
    - **force_retrain**: If True, retrain even if a model already exists.
    - **model_type**: Model architecture ("transformer-tft" default).
    """
    if training_service.is_training:
        raise HTTPException(status_code=409, detail="Training is already in progress")

    try:
        result = await training_service.run_training(
            symbols=request.symbols,
            force_retrain=request.force_retrain,
            model_type=request.model_type,
        )
    except RuntimeError as e:
        raise HTTPException(status_code=409, detail=str(e))

    return TrainStatusResponse(
        is_training=training_service.is_training,
        status=result.get("status", "unknown"),
        model_version=result.get("model_version"),
        started_at=result.get("started_at"),
        symbols_count=result.get("symbols_count", 0),
        symbols_qualified=result.get("symbols_qualified", 0),
        train_samples=result.get("train_samples", 0),
        val_samples=result.get("val_samples", 0),
        test_samples=result.get("test_samples", 0),
        val_metrics=result.get("val_metrics"),
        training_duration_seconds=result.get("training_duration_seconds"),
        error=result.get("error"),
        checkpoint_path=result.get("checkpoint_path"),
    )


@router.get("/status", response_model=TrainStatusResponse)
async def get_training_status(
    training_service: TrainingService = Depends(get_training_service),
):
    """Get the current training status."""
    status = training_service.training_status
    return TrainStatusResponse(
        is_training=training_service.is_training,
        status=status.get("status", "idle"),
        model_version=status.get("model_version"),
        started_at=status.get("started_at"),
        symbols_count=status.get("symbols_count", 0),
        symbols_qualified=status.get("symbols_qualified", 0),
        train_samples=status.get("train_samples", 0),
        val_samples=status.get("val_samples", 0),
        test_samples=status.get("test_samples", 0),
        val_metrics=status.get("val_metrics"),
        training_duration_seconds=status.get("training_duration_seconds"),
        error=status.get("error"),
        checkpoint_path=status.get("checkpoint_path"),
    )


@router.get("/models", response_model=ModelsListResponse)
async def list_models(
    model_type: Optional[str] = None,
    status: Optional[str] = None,
    limit: int = 20,
    db: AsyncSession = Depends(get_feature_store_db),
):
    """List trained models from the database."""
    registry = ForecastModelRegistry(db)
    records = await registry.list_models(
        model_type=model_type,
        status=status,
        limit=limit,
    )
    models = [
        ModelInfoResponse(
            version=r.model_version,
            model_type=r.model_type,
            checkpoint_path=r.checkpoint_path,
            symbols_trained=r.symbols_trained or [],
            val_metrics=r.val_metrics,
            created_at=r.created_at.isoformat() if r.created_at else "",
            status=r.status,
        )
        for r in records
    ]
    return ModelsListResponse(models=models, total=len(models))


@router.get("/models/latest", response_model=Optional[ModelInfoResponse])
async def get_latest_model(
    model_type: str = "transformer-tft",
    db: AsyncSession = Depends(get_feature_store_db),
):
    """Get the latest completed model of a given type."""
    registry = ForecastModelRegistry(db)
    record = await registry.get_latest_active_model(model_type=model_type)
    if not record:
        return None
    return ModelInfoResponse(
        version=record.model_version,
        model_type=record.model_type,
        checkpoint_path=record.checkpoint_path,
        symbols_trained=record.symbols_trained or [],
        val_metrics=record.val_metrics,
        created_at=record.created_at.isoformat() if record.created_at else "",
        status=record.status,
    )


@router.post("/load", response_model=dict)
async def load_latest_model(
    training_service: TrainingService = Depends(get_training_service),
):
    """Load the latest trained model from disk into memory for inference."""
    success = await training_service.load_latest_model()
    if not success:
        return {
            "success": False,
            "message": "No trained model found or failed to load",
            "loaded_versions": [],
        }
    versions = ModelRegistry.list_versions()
    return {
        "success": True,
        "message": f"Loaded model version: {versions[-1] if versions else 'unknown'}",
        "loaded_versions": versions,
    }


@router.get("/available-models", response_model=List[str])
async def get_available_models():
    """List model versions currently loaded in memory for inference."""
    return ModelRegistry.list_versions()