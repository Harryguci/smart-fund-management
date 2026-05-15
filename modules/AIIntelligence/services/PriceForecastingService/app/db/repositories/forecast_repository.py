"""Repository for working with price forecast results."""

from datetime import datetime, timedelta
from typing import List, Optional, Dict, Any
from sqlalchemy import Select, select, desc
from sqlalchemy.ext.asyncio import AsyncSession
import json

from app.db.models.price_forecast import PriceForecast
from app.db.repositories._uuid import normalize_uuid
from app.schemas.forecast import PriceForecastPoint


class ForecastRepository:
    """Data access layer for price forecast results."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def save_forecast(
        self,
        tenant_id: Optional[str],
        symbol: str,
        current_price: float,
        predictions: List[Dict[str, Any]],
        model_version: str,
        confidence_score: float,
        models_used: List[str],
        model_weights: Optional[Dict[str, float]] = None
    ) -> List[PriceForecast]:
        """
        Persist a new price forecast with multiple prediction points.
        
        Args:
            tenant_id: Optional tenant ID for multi-tenancy
            symbol: Stock ticker symbol
            current_price: Current market price
            predictions: List of prediction dictionaries with date, predicted_price, etc.
            model_version: Model version used
            confidence_score: Overall confidence score
            models_used: List of model names used
            model_weights: Optional dictionary of model weights
            
        Returns:
            List of saved PriceForecast objects (one per prediction point)
        """
        saved_forecasts = []
        forecast_date = datetime.utcnow()
        tenant_uuid = normalize_uuid(tenant_id)
        
        for prediction in predictions:
            forecast_point = PriceForecast(
                tenant_id=tenant_uuid,
                symbol=symbol.upper(),
                forecast_date=datetime.fromisoformat(prediction['date'].replace('Z', '+00:00')),
                current_price=current_price,
                predicted_price=prediction['predicted_price'],
                confidence_lower=prediction.get('confidence_lower'),
                confidence_upper=prediction.get('confidence_upper'),
                model_version=model_version,
                features_json=json.dumps({
                    'confidence_score': confidence_score,
                    'models_used': models_used,
                    'model_weights': model_weights or {},
                    'prediction_index': predictions.index(prediction)
                })
            )
            self._session.add(forecast_point)
            saved_forecasts.append(forecast_point)
        
        await self._session.commit()
        
        # Refresh all saved instances
        for forecast in saved_forecasts:
            await self._session.refresh(forecast)
        
        return saved_forecasts

    async def get_latest_forecast(
        self, symbol: str, tenant_id: Optional[str] = None
    ) -> Optional[PriceForecast]:
        """
        Get the most recent forecast for a symbol.
        
        Returns the latest forecast point (by forecast_date) for the symbol.
        """
        stmt: Select = (
            select(PriceForecast)
            .where(
                PriceForecast.symbol == symbol.upper(),
                PriceForecast.forecast_date >= datetime.utcnow() - timedelta(days=1)
            )
        )
        
        if tenant_id:
            stmt = stmt.where(PriceForecast.tenant_id == str(normalize_uuid(tenant_id)))
        
        stmt = stmt.order_by(desc(PriceForecast.forecast_date)).limit(1)
        
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none()

    async def get_forecast_history(
        self, symbol: str, limit: int = 10, tenant_id: Optional[str] = None
    ) -> List[PriceForecast]:
        """
        Get historical forecasts for a symbol.
        
        Returns the most recent forecast sets (grouped by creation time).
        """
        # First get distinct forecast run timestamps for this symbol.
        subquery = (
            select(PriceForecast.created_at)
            .where(PriceForecast.symbol == symbol.upper())
            .distinct()
            .order_by(desc(PriceForecast.created_at))
            .limit(limit)
            .subquery()
        )

        stmt: Select = (
            select(PriceForecast)
            .where(
                PriceForecast.symbol == symbol.upper(),
                PriceForecast.created_at.in_(select(subquery.c.created_at))
            )
        )
        
        if tenant_id:
            stmt = stmt.where(PriceForecast.tenant_id == str(normalize_uuid(tenant_id)))
        
        stmt = stmt.order_by(desc(PriceForecast.created_at), PriceForecast.forecast_date)
        
        result = await self._session.execute(stmt)
        return list(result.scalars().all())

    async def get_forecast_by_date(
        self, symbol: str, forecast_date: datetime, tenant_id: Optional[str] = None
    ) -> List[PriceForecast]:
        """
        Get all forecast points for a specific forecast date.
        
        Returns all prediction points (for different future dates) for a given forecast run.
        """
        # Find all forecasts generated at approximately the same time (within 1 hour)
        start_date = forecast_date - timedelta(hours=1)
        end_date = forecast_date + timedelta(hours=1)
        
        stmt: Select = (
            select(PriceForecast)
            .where(
                PriceForecast.symbol == symbol.upper(),
                PriceForecast.forecast_date >= start_date,
                PriceForecast.forecast_date <= end_date
            )
        )
        
        if tenant_id:
            stmt = stmt.where(PriceForecast.tenant_id == str(normalize_uuid(tenant_id)))
        
        stmt = stmt.order_by(PriceForecast.forecast_date)
        
        result = await self._session.execute(stmt)
        return list(result.scalars().all())

    def to_dict(self, forecast: PriceForecast) -> Dict[str, Any]:
        """Convert PriceForecast ORM object to dictionary."""
        features = json.loads(forecast.features_json) if forecast.features_json else {}
        
        return {
            'id': str(forecast.id),
            'symbol': forecast.symbol,
            'forecast_date': forecast.forecast_date.isoformat(),
            'current_price': forecast.current_price,
            'predicted_price': forecast.predicted_price,
            'confidence_lower': forecast.confidence_lower,
            'confidence_upper': forecast.confidence_upper,
            'model_version': forecast.model_version,
            'confidence_score': features.get('confidence_score', 0.7),
            'models_used': features.get('models_used', []),
            'model_weights': features.get('model_weights', {}),
            'created_at': forecast.created_at.isoformat(),
            'updated_at': forecast.updated_at.isoformat()
        }
