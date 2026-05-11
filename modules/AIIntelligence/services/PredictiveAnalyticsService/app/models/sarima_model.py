"""SARIMA model for price forecasting.

Uses statsmodels SARIMAX with automatic order selection via AIC grid search.
Handles seasonality detection, model fitting, forecast generation with
native prediction intervals.
"""

import logging
import warnings
from datetime import date, timedelta
from typing import Any, Dict, List, Optional, Tuple

import numpy as np
import pandas as pd
from statsmodels.tsa.statespace.sarimax import SARIMAX
from statsmodels.tsa.stattools import adfuller

logger = logging.getLogger(__name__)

# Suppress convergence warnings for rapid grid search
warnings.filterwarnings("ignore", category=UserWarning, module="statsmodels")


# ──────────────────────────────────────────────
#  Helper: stationarity check
# ──────────────────────────────────────────────


def _check_stationarity(series: np.ndarray) -> Tuple[bool, int]:
    """
    ADF test for stationarity.

    Returns:
        (is_stationary, d) where d=0 if stationary, d=1 if differencing needed.
    """
    try:
        result = adfuller(series, autolag="AIC")
        p_value = result[1]
        if p_value < 0.05:
            return True, 0
        return False, 1
    except Exception as e:
        logger.warning("ADF test failed: %s, defaulting to d=1", e)
        return False, 1


# ──────────────────────────────────────────────
#  Auto order selection
# ──────────────────────────────────────────────


def _aic_grid_search(
    series: np.ndarray,
    d: int,
    seasonal_periods: List[int],
    max_pq: int = 2,
    max_PQ: int = 1,
) -> Tuple[Tuple[int, int, int], Tuple[int, int, int, int]]:
    """
    Grid search over (p, q, P, Q) to find the combination with lowest AIC.

    Args:
        series: The (possibly differenced) time series.
        d: Differencing order.
        seasonal_periods: List of seasonal periods to test (e.g. [5, 20]).
        max_pq: Maximum p and q to try.
        max_PQ: Maximum P and Q to try.

    Returns:
        (order, seasonal_order) as ((p,d,q), (P,D,Q,s)).
    """
    best_aic = float("inf")
    best_order = (1, d, 1)
    best_seasonal_order = (0, 0, 0, 0)

    for s in seasonal_periods:
        D = 1 if s > 1 else 0
        for p in range(0, max_pq + 1):
            for q in range(0, max_pq + 1):
                for P in range(0, max_PQ + 1):
                    for Q in range(0, max_PQ + 1):
                        # Skip trivial (0,0) combinations with no AR/MA
                        if p == 0 and q == 0 and P == 0 and Q == 0:
                            continue
                        try:
                            order = (p, d, q)
                            seasonal = (P, D, Q, s)
                            with warnings.catch_warnings():
                                warnings.simplefilter("ignore")
                                model = SARIMAX(
                                    series,
                                    order=order,
                                    seasonal_order=seasonal,
                                    enforce_stationarity=False,
                                    enforce_invertibility=False,
                                    trend="c",
                                )
                                result = model.fit(
                                    maxiter=100,
                                    disp=False,
                                    method="powell",  # more stable for small grids
                                )
                            if result.aic < best_aic:
                                best_aic = result.aic
                                best_order = order
                                best_seasonal_order = seasonal
                        except Exception:
                            continue

    return best_order, best_seasonal_order


def auto_select_sarima_order(
    close_prices: np.ndarray,
) -> Tuple[Tuple[int, int, int], Tuple[int, int, int, int]]:
    """
    Automatically select SARIMA(p,d,q)(P,D,Q,s) orders using AIC.

    Strategy:
    1. Check stationarity → determine d.
    2. Choose seasonal periods based on data length.
    3. Grid search over reasonable p, q, P, Q values.

    Args:
        close_prices: Array of daily close prices.

    Returns:
        ((p,d,q), (P,D,Q,s)) tuple for SARIMAX.
    """
    if len(close_prices) < 10:
        logger.warning("Too few data points for SARIMA, using ARIMA(1,1,1)")
        return (1, 1, 1), (0, 0, 0, 0)

    series = close_prices.astype(np.float64)

    # Ensure no zeros or negatives (prices should always be > 0)
    if np.any(series <= 0):
        series = np.maximum(series, 1e-8)
        logger.warning("Found non-positive prices, clamped to 1e-8")

    # Check stationarity
    is_stationary, d = _check_stationarity(series)

    # Determine seasonal periods based on data length
    n = len(series)
    seasonal_periods = []
    if n >= 15:
        seasonal_periods.append(5)  # Weekly (5 trading days)
    if n >= 80:
        seasonal_periods.append(20)  # Monthly (~20 trading days)
    if n >= 260:
        seasonal_periods.append(60)  # Quarterly (~60 trading days)

    if not seasonal_periods:
        # No seasonality testing possible, use simple ARIMA
        logger.info("Insufficient data for seasonal search, using ARIMA(1,%d,1)", d)
        return (1, d, 1), (0, 0, 0, 0)

    logger.info(
        "Auto-selecting SARIMA orders: n=%d, d=%d, seasonal_periods=%s",
        n, d, seasonal_periods,
    )

    order, seasonal_order = _aic_grid_search(series, d, seasonal_periods)

    logger.info(
        "Selected SARIMA orders: order=%s, seasonal=%s (AIC=%.2f)",
        order, seasonal_order,
    )
    return order, seasonal_order


# ──────────────────────────────────────────────
#  SARIMA forecast generation
# ──────────────────────────────────────────────


class SarimaCache:
    """Simple in-memory cache for fitted SARIMA models keyed by symbol + data hash."""

    def __init__(self, max_size: int = 50):
        self._cache: Dict[str, Any] = {}
        self._max_size = max_size

    def _make_key(self, symbol: str, close_prices: np.ndarray) -> str:
        """Generate a cache key from symbol and a hash of the last 10 prices."""
        tail_hash = hash(tuple(close_prices[-10:].round(4)))
        return f"{symbol.upper()}:{tail_hash}"

    def get(self, symbol: str, close_prices: np.ndarray) -> Optional[Any]:
        """Get cached model result."""
        key = self._make_key(symbol, close_prices)
        return self._cache.get(key)

    def set(self, symbol: str, close_prices: np.ndarray, model_result: Any) -> None:
        """Cache a fitted model result."""
        key = self._make_key(symbol, close_prices)
        if len(self._cache) >= self._max_size:
            # Evict oldest entry
            oldest = next(iter(self._cache))
            del self._cache[oldest]
        self._cache[key] = model_result

    def invalidate(self, symbol: str) -> None:
        """Invalidate all cache entries for a symbol."""
        keys_to_delete = [k for k in self._cache if k.startswith(f"{symbol.upper()}:")]
        for k in keys_to_delete:
            del self._cache[k]


# Global cache instance
_sarima_cache = SarimaCache()


def generate_sarima_forecast(
    close_prices: np.ndarray,
    symbol: str,
    horizon_days: int = 30,
    use_cache: bool = True,
) -> Dict[str, Any]:
    """
    Generate a SARIMA-based price forecast.

    Steps:
    1. Check cache for existing fitted model.
    2. Auto-select SARIMA orders if not cached.
    3. Fit SARIMAX model.
    4. Generate forecast with 95% prediction intervals.

    Args:
        close_prices: Array of daily close prices.
        symbol: Ticker symbol (for cache key).
        horizon_days: Forecast horizon.
        use_cache: Whether to cache the fitted model.

    Returns:
        Dict with keys:
            - 'points': list of {timestamp, predicted_price, confidence_lower, confidence_upper}
            - 'current_price': last close price
            - 'model_version': "sarima-v1.0"
            - 'order': the (p,d,q) tuple used
            - 'seasonal_order': the (P,D,Q,s) tuple used
    """
    if len(close_prices) < 5:
        raise ValueError(f"Insufficient data for SARIMA: {len(close_prices)} points < 5")

    prices = close_prices.astype(np.float64)
    if np.any(prices <= 0):
        prices = np.maximum(prices, 1e-8)

    # Check cache
    cached_result = None
    if use_cache:
        cached_result = _sarima_cache.get(symbol, prices)

    if cached_result is not None:
        logger.info("Using cached SARIMA model for %s", symbol)
        order = cached_result["order"]
        seasonal_order = cached_result["seasonal_order"]
        fit_result = cached_result["fit_result"]
    else:
        # Auto-select orders
        order, seasonal_order = auto_select_sarima_order(prices)

        # Fit SARIMAX
        logger.info(
            "Fitting SARIMA%s%s for %s (n=%d)",
            order, seasonal_order, symbol, len(prices),
        )
        try:
            model = SARIMAX(
                prices,
                order=order,
                seasonal_order=seasonal_order,
                enforce_stationarity=False,
                enforce_invertibility=False,
                trend="c",
            )
            fit_result = model.fit(maxiter=200, disp=False, method="lbfgs")
        except Exception as e:
            logger.warning(
                "SARIMA(%s)(%s) failed for %s: %s, falling back to ARIMA(1,1,1)",
                order, seasonal_order, symbol, e,
            )
            # Fallback to simple ARIMA
            order = (1, 1, 1)
            seasonal_order = (0, 0, 0, 0)
            model = SARIMAX(prices, order=order, trend="c")
            fit_result = model.fit(maxiter=200, disp=False, method="lbfgs")

        if use_cache:
            _sarima_cache.set(symbol, prices, {
                "order": order,
                "seasonal_order": seasonal_order,
                "fit_result": fit_result,
            })

    # Generate forecast with prediction intervals
    try:
        prediction = fit_result.get_prediction(
            start=len(prices),
            end=len(prices) + horizon_days - 1,
            dynamic=True,
        )
        pred_summary = prediction.summary_frame(alpha=0.05)
    except Exception as e:
        logger.warning("SARIMA prediction failed for %s: %s, using forecast()", symbol, e)
        # Fallback: use forecast() without intervals
        forecast_values = fit_result.forecast(steps=horizon_days)
        pred_summary = pd.DataFrame({
            "mean": forecast_values,
            "mean_se": 0,
            "obs_ci_lower": forecast_values * 0.9,
            "obs_ci_upper": forecast_values * 1.1,
        })

    current_price = float(prices[-1])
    points = []
    last_date = date.today()

    for i in range(horizon_days):
        target_date = last_date + timedelta(days=i + 1)
        ts = target_date.isoformat() + "T00:00:00Z"

        if i < len(pred_summary):
            pred_price = float(pred_summary["mean"].iloc[i])
            ci_lower = float(pred_summary["obs_ci_lower"].iloc[i])
            ci_upper = float(pred_summary["obs_ci_upper"].iloc[i])
        else:
            pred_price = current_price
            ci_lower = current_price * 0.9
            ci_upper = current_price * 1.1

        points.append({
            "timestamp": ts,
            "predicted_price": round(float(pred_price), 2),
            "confidence_lower": round(float(max(ci_lower, 0.01)), 2),
            "confidence_upper": round(float(ci_upper), 2),
        })

    model_version = f"sarima-v1.0"
    logger.info(
        "SARIMA forecast for %s: order=%s, seasonal=%s, horizon=%dd, n_obs=%d",
        symbol, order, seasonal_order, horizon_days, len(prices),
    )

    return {
        "symbol": symbol,
        "current_price": current_price,
        "points": points,
        "model_version": model_version,
        "order": order,
        "seasonal_order": seasonal_order,
    }


def invalidate_sarima_cache(symbol: Optional[str] = None) -> None:
    """
    Invalidate SARIMA model cache.

    Args:
        symbol: If provided, only invalidate for that symbol. If None, clear all.
    """
    if symbol:
        _sarima_cache.invalidate(symbol)
        logger.info("Invalidated SARIMA cache for %s", symbol)
    else:
        _sarima_cache = SarimaCache()
        logger.info("Invalidated all SARIMA cache")