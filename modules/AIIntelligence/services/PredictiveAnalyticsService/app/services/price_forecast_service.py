import logging
import json
import pandas as pd
import numpy as np
from datetime import date, datetime, timedelta, timezone
from typing import List, Dict, Any, Optional

from app.db.repositories.feature_store import FeatureStoreRepository
from app.integrations.redis_client import redis_client
from app.services.market_data_client import fetch_eod_bars, fetch_live_quote
from app.services.forecast_visualization import build_forecast_chart_data, render_forecast_chart
from app.schemas.price import PriceForecastPoint, PriceForecastResponse
from app.core.config import settings

logger = logging.getLogger(__name__)

def _naive_utc_now() -> datetime:
    """Return a naive (no timezone) UTC datetime for DB storage."""
    return datetime.utcnow()

def _safe_float(value: Any, default: float = 0.0) -> float:
    """Convert value to float, replacing NaN/None with default."""
    if value is None or (isinstance(value, float) and np.isnan(value)):
        return default
    try:
        return float(value)
    except (ValueError, TypeError):
        return default

class PriceForecastService:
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
        persist_forecast: bool = True,
    ) -> PriceForecastResponse:
        """
        Generate or fetch price forecast for a symbol.
        UC 2.2.1 & 2.2.2
        """
        historical_prices: list[float] = []

        # 1. Try to fetch from DB first
        if not force_refresh:
            latest = await self.repository.get_latest_forecast(
                symbol,
                forecast_tier=horizon_tier,
                horizon_days=horizon_days if not horizon_tier else None,
            )
            if latest and str(latest.model_version).startswith("fallback"):
                logger.info(
                    "Ignoring cached fallback forecast for %s; regenerating",
                    symbol,
                )
                latest = None
            if latest:
                stored = latest.generated_at
                if hasattr(stored, 'tzinfo') and stored.tzinfo is not None:
                    stored_utc = stored
                else:
                    stored_utc = stored.replace(tzinfo=timezone.utc)
                if (datetime.now(timezone.utc) - stored_utc).total_seconds() < 3600:
                    logger.info("Using cached forecast for %s from %s", symbol, latest.generated_at)
                    response = PriceForecastResponse(
                        symbol=latest.symbol,
                        generated_at=latest.generated_at,
                        horizon_days=latest.horizon_days,
                        horizon_tier=latest.forecast_tier or horizon_tier,
                        current_price=latest.current_price,
                        points=[PriceForecastPoint(**p) for p in latest.forecast_data],
                        model_version=latest.model_version,
                        confidence_level=latest.confidence_level,
                        chart_data=build_forecast_chart_data(
                            symbol=latest.symbol,
                            current_price=latest.current_price,
                            forecast_points=latest.forecast_data,
                        ),
                    )
                    return self._attach_visuals(response, latest.symbol, historical_prices)

        # 2. Fetch current price from live sources (Redis → MarketDataService API)
        current_price = await self._get_live_price(symbol)
        if current_price is None or current_price <= 0:
            logger.error("Cannot determine current price for %s; cannot generate forecast", symbol)
            return self._generate_fallback_forecast(symbol, horizon_days)

        # 3. Fetch historical EOD price bars for mean-return & volatility estimation
        eod_bars = await fetch_eod_bars(
            symbol,
            bearer_token=bearer_token or "",
            from_date=(date.today() - timedelta(days=365)),
            limit=252,
        )
        historical_prices = self._extract_close_prices(eod_bars)

        # 4. Fetch technical features (RSI, sentiment) for supplementary context
        features = await self.repository.get_latest_features(symbol, limit=60)

        # 5. Try ML ensemble forecast from PriceForecastingService
        if settings.USE_ML_ENSEMBLE_FORECAST and settings.PRICE_FORECASTING_SERVICE_URL:
            ml_result = await self._try_ml_ensemble_forecast(
                symbol,
                horizon_days,
                include_confidence,
                historical_prices=historical_prices,
                horizon_tier=horizon_tier,
            )
            if ml_result:
                return ml_result

        # 6. Compute forecast parameters
        #    - mean_daily_return: from actual close prices on consecutive trading days
        #    - daily_volatility: from actual daily returns (price-based, not RSI)
        mean_daily_return, daily_volatility = self._compute_return_and_volatility(eod_bars)

        # If EOD bars are insufficient, fallback to feature-based estimation
        if mean_daily_return is None or daily_volatility is None:
            mean_daily_return, daily_volatility = self._estimate_from_features(features)

        # 7. Generate forecast trajectory
        forecast_points = self._generate_trajectory(
            current_price=current_price,
            mean_daily_return=mean_daily_return,
            daily_volatility=daily_volatility,
            horizon_days=horizon_days,
            include_confidence=include_confidence
        )

        generated_at = _naive_utc_now()
        response = PriceForecastResponse(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            horizon_tier=horizon_tier,
            current_price=current_price,
            points=[PriceForecastPoint(**p) for p in forecast_points],
            model_version="statistical-v1.1",
            confidence_level=settings.CONFIDENCE_LEVEL,
            chart_data=build_forecast_chart_data(
                symbol=symbol,
                current_price=current_price,
                forecast_points=forecast_points,
                historical_prices=historical_prices,
            ),
        )

        # 8. Persist to DB (skip during parallel analysis report generation)
        if persist_forecast:
            await self.repository.save_forecast(
                symbol=symbol,
                generated_at=generated_at,
                horizon_days=horizon_days,
                forecast_tier=horizon_tier,
                model_version="statistical-v1.1",
                current_price=current_price,
                forecast_data=forecast_points,
                confidence_level=settings.CONFIDENCE_LEVEL,
            )

        return self._attach_visuals(response, symbol, historical_prices)

    async def _get_live_price(self, symbol: str) -> Optional[float]:
        """
        Attempt to get the current price from Redis cache (populated by MarketDataService),
        then fallback to MarketDataService REST API.
        
        Redis key must match MarketDataService's RedisQuoteCache: 'quote:{SYMBOL}'
        The stored value is a JSON-serialized NormalizedQuote with a 'lastPrice' field.
        """
        sym_upper = symbol.upper()

        # --- Attempt 1: Redis cache (quote:{SYMBOL}) ---
        try:
            cached_json = await redis_client.get(f"quote:{sym_upper}")
            if cached_json:
                try:
                    parsed = json.loads(cached_json)
                    # Try common field name variations
                    price = _safe_float(
                        parsed.get("lastPrice") or
                        parsed.get("LastPrice") or
                        parsed.get("price") or
                        parsed.get("close") or
                        parsed.get("last_price")
                    )
                    if price and price > 0:
                        logger.info("Live price for %s from Redis cache: %s", sym_upper, price)
                        return price
                except (json.JSONDecodeError, TypeError, ValueError) as e:
                    logger.warning("Failed to parse Redis price JSON for %s: %s", sym_upper, e)
        except Exception as e:
            logger.warning("Redis read failed for %s: %s", sym_upper, e)

        # --- Attempt 2: internal MarketDataService quote (no JWT) ---
        internal_price = await fetch_live_quote(sym_upper)
        if internal_price and internal_price > 0:
            logger.info("Live price for %s from internal MarketData API: %s", sym_upper, internal_price)
            return internal_price

        # --- No price could be determined ---
        logger.error("Could not determine live price for %s from any source", sym_upper)
        return None

    async def _try_ml_ensemble_forecast(
        self,
        symbol: str,
        horizon_days: int,
        include_confidence: bool,
        *,
        historical_prices: Optional[list[float]] = None,
        horizon_tier: Optional[str] = None,
    ) -> Optional[PriceForecastResponse]:
        """
        Attempt to get an ML ensemble forecast from PriceForecastingService.
        
        Falls back to None (statistical model) if the service is unavailable.
        """
        try:
            from app.integrations.price_forecasting_client import price_forecasting_client
            
            logger.info("Attempting ML ensemble forecast for %s via PriceForecastingService", symbol)
            
            ml_result = await price_forecasting_client.get_ml_forecast(
                symbol=symbol,
                horizon=horizon_days,
                include_confidence=include_confidence,
                include_sentiment=True,
                use_ensemble=True
            )
            
            if not ml_result:
                logger.info("ML ensemble service unavailable for %s, falling back to statistical", symbol)
                return None
            
            # Convert ML prediction format to our schema format
            predictions = ml_result.get("predictions", [])
            points = []
            
            for pred in predictions:
                forecast_date = pred.get("date", "")
                # Convert ISO date to timestamp format expected by PriceForecastPoint
                ts = pred.get("date", "")
                if not ts:
                    ts = (date.today() + timedelta(days=len(points) + 1)).isoformat() + "T00:00:00Z"
                
                points.append({
                    "timestamp": ts,
                    "predicted_price": pred.get("predicted_price", 0),
                    "confidence_lower": pred.get("confidence_lower"),
                    "confidence_upper": pred.get("confidence_upper")
                })
            
            current_price = ml_result.get("current_price", 0)
            confidence_score = ml_result.get("confidence_score", 0.7)
            model_version = ml_result.get("model_version", "ml-ensemble-v1.0")
            models_used = ml_result.get("models_used", [])
            
            # Build enhanced model version string
            if models_used:
                model_version = f"ml-ensemble-{'-'.join(models_used[:3])}"
            
            generated_at = _naive_utc_now()
            
            # Persist ML forecast to DB
            try:
                await self.repository.save_forecast(
                    symbol=symbol,
                    generated_at=generated_at,
                    horizon_days=horizon_days,
                    forecast_tier=horizon_tier,
                    model_version=model_version,
                    current_price=float(current_price),
                    forecast_data=points,
                    confidence_level=confidence_score
                )
            except Exception as e:
                logger.warning("Failed to persist ML forecast for %s: %s", symbol, e)
            
            logger.info(
                "ML ensemble forecast generated for %s: model=%s, confidence=%.2f, models=%s",
                symbol, model_version, confidence_score, models_used
            )
            
            response = PriceForecastResponse(
                symbol=symbol,
                generated_at=generated_at,
                horizon_days=horizon_days,
                horizon_tier=horizon_tier,
                current_price=float(current_price),
                points=[PriceForecastPoint(**p) for p in points],
                model_version=model_version,
                confidence_level=confidence_score,
                chart_data=build_forecast_chart_data(
                    symbol=symbol,
                    current_price=float(current_price),
                    forecast_points=points,
                    historical_prices=historical_prices,
                ),
            )
            return self._attach_visuals(response, symbol, historical_prices)
            
        except ImportError:
            logger.debug("PriceForecastingClient not available, falling back to statistical forecast")
            return None
        except Exception as e:
            logger.warning("ML ensemble forecast attempt failed for %s: %s", symbol, e)
            return None

    @staticmethod
    def _compute_return_and_volatility(
        eod_bars: list[dict[str, Any]]
    ) -> tuple[Optional[float], Optional[float]]:
        """
        Compute mean daily return (as a decimal, e.g. 0.001 for 0.1%) and
        daily volatility (standard deviation of daily returns) from a list
        of EOD bar dicts that have a 'close' field.
        
        Returns (None, None) if insufficient data (< 5 bars).
        """
        if not eod_bars or len(eod_bars) < 5:
            return None, None

        closes = []
        for b in eod_bars:
            c = b.get("close")
            if isinstance(c, (int, float)) and c > 0:
                closes.append(float(c))
            elif isinstance(c, str):
                try:
                    v = float(c)
                    if v > 0:
                        closes.append(v)
                except ValueError:
                    continue

        if len(closes) < 5:
            return None, None

        # Daily returns
        closes_arr = np.array(closes, dtype=np.float64)
        daily_returns = (closes_arr[1:] - closes_arr[:-1]) / closes_arr[:-1]

        if len(daily_returns) < 2:
            return None, None

        # Remove extreme outliers (more than 5 std from mean) for stability
        mean_ret = float(np.mean(daily_returns))
        std_ret = float(np.std(daily_returns, ddof=1))
        if std_ret > 0:
            filtered = daily_returns[np.abs(daily_returns - mean_ret) <= 5.0 * std_ret]
            if len(filtered) >= 2:
                mean_ret = float(np.mean(filtered))
                std_ret = float(np.std(filtered, ddof=1))

        # Clamp to realistic ranges
        mean_ret = max(min(mean_ret, 0.03), -0.03)      # max +/- 3% per day
        std_ret = max(min(std_ret, 0.08), 0.005)         # 0.5% .. 8% daily vol

        return mean_ret, std_ret

    @staticmethod
    def _estimate_from_features(
        features: list[Any]
    ) -> tuple[float, float]:
        """
        Fallback estimation when EOD price history is unavailable.
        Use RSI and sentiment from feature store to estimate plausible
        daily return and volatility.
        """
        if not features or len(features) < 5:
            return 0.0005, 0.02  # 0.05% daily drift, 2% daily vol

        df = pd.DataFrame([{
            "rsi": f.rsi_14,
            "sentiment": f.sentiment_score
        } for f in features])

        avg_sentiment = _safe_float(df["sentiment"].mean(), 0.0)

        # Sentiment range ~[-1, 1]; map to daily return: -0.2% to +0.3%
        daily_return = avg_sentiment * 0.002 + 0.0005
        daily_return = max(min(daily_return, 0.005), -0.003)

        # RSI-based volatility: RSI 30-70 => normal ~1.5%, >70 or <30 => elevated ~2.5%
        recent_features = features[:min(len(features), 20)]
        rsi_vals = [f.rsi_14 for f in recent_features if f.rsi_14 is not None]
        if rsi_vals:
            avg_rsi = sum(rsi_vals) / len(rsi_vals)
            if avg_rsi > 70 or avg_rsi < 30:
                daily_vol = 0.025
            else:
                daily_vol = 0.015
        else:
            daily_vol = 0.02

        return daily_return, daily_vol

    @staticmethod
    def _generate_trajectory(
        current_price: float,
        mean_daily_return: float,
        daily_volatility: float,
        horizon_days: int,
        include_confidence: bool = True
    ) -> list[dict[str, Any]]:
        """
        Generate a forecast trajectory using geometric random walk with drift.
        
        The projected price at day i (1-indexed) is:
            P_i = P_0 * exp( (mu - 0.5 * sigma^2) * i + sigma * sqrt(i) * z )
        where z=0 (median path) for the predicted_price, and z = +/- 1.96 for
        the 95% confidence interval (approximate normal).
        """
        if current_price <= 0:
            raise ValueError("Invalid current_price; must be positive")

        drift = mean_daily_return - 0.5 * (daily_volatility ** 2)

        # 95% CI z-score = 1.96
        z_score = 1.96

        points: list[dict[str, Any]] = []
        last_date = date.today()

        for i in range(1, horizon_days + 1):
            target_date = last_date + timedelta(days=i)

            # Median path: z=0
            pred_price = current_price * np.exp(drift * i)

            # Confidence interval spread grows with sqrt(time)
            if include_confidence:
                spread_factor = daily_volatility * np.sqrt(i) * z_score
                # log-normal confidence: price * exp( +/- spread_factor )
                confidence_lower = current_price * np.exp(drift * i - spread_factor)
                confidence_upper = current_price * np.exp(drift * i + spread_factor)
                # Ensure lower bound is non-negative
                confidence_lower = max(confidence_lower, 0.01)
            else:
                confidence_lower = None
                confidence_upper = None

            ts = target_date.isoformat() + "T00:00:00Z"

            points.append({
                "timestamp": ts,
                "predicted_price": round(float(pred_price), 2),
                "confidence_lower": round(float(confidence_lower), 2) if include_confidence else None,
                "confidence_upper": round(float(confidence_upper), 2) if include_confidence else None
            })

        return points

    def _generate_fallback_forecast(self, symbol: str, horizon_days: int) -> PriceForecastResponse:
        """
        Last-resort fallback when NO price data is available at all.
        Returns a 0-price forecast so consumers can detect "no data".
        """
        points = []
        now = date.today()
        for i in range(1, horizon_days + 1):
            d = now + timedelta(days=i)
            ts = d.isoformat() + "T00:00:00Z"
            points.append({
                "timestamp": ts,
                "predicted_price": 0.0,
                "confidence_lower": 0.0,
                "confidence_upper": 0.0
            })
        generated_at = _naive_utc_now()
        logger.warning("Returning fallback 0-price forecast for %s (no data source available)", symbol)
        response = PriceForecastResponse(
            symbol=symbol,
            generated_at=generated_at,
            horizon_days=horizon_days,
            current_price=0.0,
            points=[PriceForecastPoint(**p) for p in points],
            model_version="fallback-v1.0",
            chart_data=build_forecast_chart_data(
                symbol=symbol,
                current_price=0.0,
                forecast_points=points,
            ),
        )
        return self._attach_visuals(response, symbol)

    @staticmethod
    def _extract_close_prices(eod_bars: list[dict[str, Any]]) -> list[float]:
        """Extract close prices from EOD bars for charting."""
        closes: list[float] = []
        for bar in eod_bars or []:
            c = bar.get("close")
            if isinstance(c, (int, float)) and c > 0:
                closes.append(float(c))
            elif isinstance(c, str):
                try:
                    v = float(c)
                    if v > 0:
                        closes.append(v)
                except ValueError:
                    continue
        return closes

    def _attach_visuals(
        self,
        response: PriceForecastResponse,
        symbol: str,
        historical_prices: Optional[list[float]] = None,
    ) -> PriceForecastResponse:
        """Attach chart outputs to a forecast response."""
        forecast_points = [
            p.model_dump() if hasattr(p, "model_dump") else dict(p)
            for p in response.points
        ]
        chart_data = build_forecast_chart_data(
            symbol=symbol,
            current_price=response.current_price,
            forecast_points=forecast_points,
            historical_prices=historical_prices,
        )
        chart_path = render_forecast_chart(
            symbol=symbol,
            current_price=response.current_price,
            forecast_points=forecast_points,
            historical_prices=historical_prices,
        )
        chart_paths = [chart_path] if chart_path else []
        return response.model_copy(
            update={
                "chart_path": chart_path,
                "chart_data": chart_data,
                "chart_paths": chart_paths,
            }
        )
