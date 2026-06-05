"""Tabular boosting forecast service.

Provides a second forecasting approach based on engineered price and feature
signals. Prefers XGBoost or LightGBM when available, and falls back to
scikit-learn tree ensembles when those libraries are not installed.
"""

from __future__ import annotations

import logging
from datetime import date, datetime, timedelta
from typing import Any, Dict, List, Optional, Tuple

import numpy as np
import pandas as pd
from sklearn.ensemble import RandomForestRegressor

try:
    from xgboost import XGBRegressor  # type: ignore
except Exception:  # pragma: no cover - optional dependency
    XGBRegressor = None

try:
    from lightgbm import LGBMRegressor  # type: ignore
except Exception:  # pragma: no cover - optional dependency
    LGBMRegressor = None

from app.db.repositories.feature_store import FeatureStoreRepository
from app.schemas.price import PriceForecastPoint, PriceForecastResponse
from app.services.feature_pipeline import build_symbol_dataframe, compute_macd, compute_rsi, compute_volatility_20d
from app.services.forecast_visualization import build_forecast_chart_data, render_forecast_chart
from app.services.market_data_client import fetch_eod_bars
from app.services.price_forecast_service import PriceForecastService

logger = logging.getLogger(__name__)


class BoostingForecastService:
    """Forecast service based on tabular gradient boosting models."""

    def __init__(self, repository: FeatureStoreRepository):
        self.repository = repository

    async def get_price_forecast(
        self,
        symbol: str,
        horizon_days: int = 30,
        horizon_tier: Optional[str] = None,
        include_confidence: bool = True,
        force_refresh: bool = False,
        bearer_token: Optional[str] = None,
    ) -> PriceForecastResponse:
        sym_upper = symbol.upper()

        eod_bars = await fetch_eod_bars(
            sym_upper,
            bearer_token=bearer_token or "",
            from_date=(date.today() - timedelta(days=730)),
            limit=600,
        )
        if not eod_bars or len(eod_bars) < 30:
            logger.warning("Insufficient EOD bars for boosting forecast on %s", sym_upper)
            return PriceForecastService(self.repository)._generate_fallback_forecast(sym_upper, horizon_days)

        features = await self.repository.get_latest_features(sym_upper, limit=120)
        base_df = build_symbol_dataframe(sym_upper, eod_bars, features)
        if base_df is None or len(base_df) < 30:
            logger.warning("Insufficient feature frame for boosting forecast on %s", sym_upper)
            return PriceForecastService(self.repository)._generate_fallback_forecast(sym_upper, horizon_days)

        prepared = self._prepare_tabular_frame(base_df)
        if prepared.empty:
            return PriceForecastService(self.repository)._generate_fallback_forecast(sym_upper, horizon_days)

        feature_cols = self._feature_columns()
        train_df = prepared.dropna(subset=feature_cols + ["target"]).copy()
        if len(train_df) < 25:
            logger.warning("Insufficient rows after feature prep for %s: %d", sym_upper, len(train_df))
            return PriceForecastService(self.repository)._generate_fallback_forecast(sym_upper, horizon_days)

        X_train = train_df[feature_cols].astype(float)
        y_train = train_df["target"].astype(float)

        model_name, model = self._select_model()
        model.fit(X_train, y_train)

        train_pred = np.asarray(model.predict(X_train), dtype=np.float64)
        residuals = np.asarray(y_train - train_pred, dtype=np.float64)
        residual_std = float(np.std(residuals, ddof=1)) if len(residuals) > 1 else float(np.std(residuals))
        if not np.isfinite(residual_std) or residual_std <= 0:
            residual_std = float(np.std(y_train.values, ddof=1)) * 0.05 if len(y_train) > 1 else 1.0

        forecast_points, history_closes = self._forecast_recursively(
            history_df=base_df,
            model=model,
            feature_cols=feature_cols,
            horizon_days=horizon_days,
            include_confidence=include_confidence,
            residual_std=residual_std,
        )

        current_price = float(base_df["close"].iloc[-1])
        generated_at = datetime.utcnow()
        chart_path = render_forecast_chart(
            symbol=sym_upper,
            current_price=current_price,
            forecast_points=forecast_points,
            historical_prices=history_closes,
        )
        response = PriceForecastResponse(
            symbol=sym_upper,
            generated_at=generated_at,
            horizon_days=horizon_days,
            horizon_tier=horizon_tier,
            current_price=current_price,
            points=[PriceForecastPoint(**p) for p in forecast_points],
            model_version=f"{model_name}-v1.0",
            confidence_level=0.95,
            chart_data=build_forecast_chart_data(
                symbol=sym_upper,
                current_price=current_price,
                forecast_points=forecast_points,
                historical_prices=history_closes,
            ),
            chart_path=chart_path,
            chart_paths=[chart_path] if chart_path else [],
        )
        return response

    def _select_model(self):
        """Pick the strongest available boosting model implementation."""
        if XGBRegressor is not None:
            return (
                "boosting-xgboost",
                XGBRegressor(
                    n_estimators=200,
                    max_depth=4,
                    learning_rate=0.05,
                    subsample=0.9,
                    colsample_bytree=0.9,
                    random_state=42,
                    objective="reg:squarederror",
                ),
            )

        if LGBMRegressor is not None:
            return (
                "boosting-lightgbm",
                LGBMRegressor(
                    n_estimators=200,
                    max_depth=-1,
                    learning_rate=0.05,
                    subsample=0.9,
                    colsample_bytree=0.9,
                    random_state=42,
                ),
            )

        return (
            "boosting-rf",
            RandomForestRegressor(
                n_estimators=250,
                max_depth=8,
                min_samples_leaf=2,
                random_state=42,
                n_jobs=-1,
            ),
        )

    @staticmethod
    def _feature_columns() -> List[str]:
        return [
            "close",
            "volume",
            "sentiment_score",
            "return_1",
            "return_5",
            "ma_5",
            "ma_10",
            "ema_10",
            "lag_1",
            "lag_3",
            "lag_5",
            "rsi_14",
            "macd",
            "volatility_20d",
            "volume_ma_5",
            "volume_change_1",
            "day_of_week",
            "month",
        ]

    def _prepare_tabular_frame(self, df: pd.DataFrame) -> pd.DataFrame:
        """Convert raw symbol data into supervised learning features."""
        frame = df.copy()
        frame["date"] = pd.to_datetime(frame["date"]).dt.date
        frame["close"] = pd.to_numeric(frame["close"], errors="coerce")
        frame["volume"] = (
            pd.to_numeric(frame["volume"], errors="coerce").fillna(0.0)
            if "volume" in frame.columns
            else 0.0
        )
        frame["sentiment_score"] = (
            pd.to_numeric(frame["sentiment_score"], errors="coerce").fillna(0.0)
            if "sentiment_score" in frame.columns
            else 0.0
        )
        frame = frame.sort_values("date").reset_index(drop=True)

        close_arr = frame["close"].values.astype(np.float64)
        volume_arr = frame["volume"].values.astype(np.float64)

        frame["return_1"] = frame["close"].pct_change(1)
        frame["return_5"] = frame["close"].pct_change(5)
        frame["ma_5"] = frame["close"].rolling(5).mean()
        frame["ma_10"] = frame["close"].rolling(10).mean()
        frame["ema_10"] = frame["close"].ewm(span=10, adjust=False).mean()
        frame["lag_1"] = frame["close"].shift(1)
        frame["lag_3"] = frame["close"].shift(3)
        frame["lag_5"] = frame["close"].shift(5)
        frame["rsi_14"] = compute_rsi(close_arr, period=14)
        frame["macd"] = compute_macd(close_arr)
        frame["volatility_20d"] = compute_volatility_20d(close_arr)
        frame["volume_ma_5"] = pd.Series(volume_arr).rolling(5).mean().values
        frame["volume_change_1"] = frame["volume"].pct_change(1)
        frame["day_of_week"] = pd.to_datetime(frame["date"]).dt.dayofweek
        frame["month"] = pd.to_datetime(frame["date"]).dt.month
        frame["target"] = frame["close"].shift(-1)

        numeric_cols = self._feature_columns() + ["target"]
        for col in numeric_cols:
            frame[col] = pd.to_numeric(frame[col], errors="coerce")

        return frame

    def _forecast_recursively(
        self,
        history_df: pd.DataFrame,
        model,
        feature_cols: List[str],
        horizon_days: int,
        include_confidence: bool,
        residual_std: float,
    ) -> Tuple[List[Dict[str, Any]], List[float]]:
        """Run recursive one-step forecasts into the future."""
        forecast_points: List[Dict[str, Any]] = []
        history = history_df.copy()
        history_closes = [float(v) for v in history["close"].tolist() if float(v) > 0]
        last_volume = float(history["volume"].iloc[-1]) if "volume" in history.columns else 0.0
        last_sentiment = float(history["sentiment_score"].iloc[-1]) if "sentiment_score" in history.columns else 0.0
        last_date = pd.to_datetime(history["date"].iloc[-1]).date()

        for step in range(1, horizon_days + 1):
            prepared = self._prepare_tabular_frame(history)
            latest_row = prepared.iloc[-1]
            X_latest = latest_row[feature_cols].astype(float).to_numpy().reshape(1, -1)
            pred_price = float(model.predict(X_latest)[0])
            pred_price = max(pred_price, 0.01)

            if include_confidence:
                ci_offset = 1.28 * residual_std
                confidence_lower = max(pred_price - ci_offset, 0.01)
                confidence_upper = pred_price + ci_offset
            else:
                confidence_lower = None
                confidence_upper = None

            forecast_date = last_date + timedelta(days=step)
            forecast_points.append(
                {
                    "timestamp": forecast_date.isoformat() + "T00:00:00Z",
                    "predicted_price": round(pred_price, 2),
                    "confidence_lower": round(confidence_lower, 2) if confidence_lower is not None else None,
                    "confidence_upper": round(confidence_upper, 2) if confidence_upper is not None else None,
                }
            )

            history = pd.concat(
                [
                    history,
                    pd.DataFrame(
                        [
                            {
                                "date": forecast_date,
                                "close": pred_price,
                                "volume": last_volume,
                                "sentiment_score": last_sentiment,
                            }
                        ]
                    ),
                ],
                ignore_index=True,
            )
            history_closes.append(pred_price)

        return forecast_points, history_closes
