"""
Model Evaluation & Backtesting Framework for Price Forecasting.

Provides:
- Backtesting with walk-forward validation
- Model performance tracking (MAE, RMSE, MAPE, directional accuracy)
- Automated model weight recalibration based on historical accuracy
- Forecast-vs-actual comparison and reporting
"""

import logging
import numpy as np
from typing import Dict, List, Optional, Tuple
from datetime import datetime, timedelta
from dataclasses import dataclass, field

logger = logging.getLogger(__name__)


@dataclass
class BacktestResult:
    """Results from a single backtest run."""
    symbol: str
    model_name: str
    horizon: int
    mae: float = 0.0             # Mean Absolute Error
    rmse: float = 0.0            # Root Mean Squared Error
    mape: float = 0.0            # Mean Absolute Percentage Error
    directional_accuracy: float = 0.0  # % of correct up/down predictions
    theils_u: float = 0.0        # Theil's U statistic (< 1 means better than naive)
    num_predictions: int = 0
    errors: List[float] = field(default_factory=list)
    run_at: datetime = field(default_factory=datetime.utcnow)


class ModelEvaluator:
    """
    Evaluates forecast model performance through backtesting and live tracking.
    
    Supports:
    - Walk-forward backtesting with configurable windows
    - Multiple error metrics (MAE, RMSE, MAPE, Theil's U)
    - Directional accuracy (up/down correctness)
    - Automated performance score calculation for ensemble weighting
    """

    @staticmethod
    def compute_metrics(
        actuals: np.ndarray,
        predictions: np.ndarray
    ) -> Dict[str, float]:
        """
        Compute comprehensive error metrics between actual and predicted prices.

        Args:
            actuals: Array of actual prices
            predictions: Array of predicted prices (same length)

        Returns:
            Dictionary of metric name to value
        """
        if len(actuals) == 0 or len(predictions) == 0:
            return {
                'mae': 0.0, 'rmse': 0.0, 'mape': 0.0,
                'directional_accuracy': 0.0, 'theils_u': 1.0, 'count': 0
            }

        actuals = np.asarray(actuals, dtype=np.float64)
        predictions = np.asarray(predictions, dtype=np.float64)

        # Remove NaN values
        mask = ~(np.isnan(actuals) | np.isnan(predictions))
        actuals = actuals[mask]
        predictions = predictions[mask]

        n = len(actuals)
        if n == 0:
            return {
                'mae': 0.0, 'rmse': 0.0, 'mape': 0.0,
                'directional_accuracy': 0.0, 'theils_u': 1.0, 'count': 0
            }

        errors = predictions - actuals
        abs_errors = np.abs(errors)

        # MAE
        mae = float(np.mean(abs_errors))

        # RMSE
        rmse = float(np.sqrt(np.mean(errors ** 2)))

        # MAPE (with protection against zero actuals)
        mape_mask = actuals > 1e-8
        if mape_mask.sum() > 0:
            mape = float(np.mean(np.abs(errors[mape_mask] / actuals[mape_mask]))) * 100
        else:
            mape = 0.0

        # Directional Accuracy
        if n >= 2:
            actual_dirs = np.diff(actuals) > 0
            pred_dirs = np.diff(predictions) > 0
            directional_accuracy = float(np.mean(actual_dirs == pred_dirs)) * 100
        else:
            directional_accuracy = 0.0

        # Theil's U statistic
        if n >= 2:
            naive_forecast_errors = np.diff(actuals)
            naive_mse = np.mean(naive_forecast_errors ** 2)
            if naive_mse > 1e-10:
                theils_u = float(np.sqrt(np.mean(errors[1:] ** 2)) / np.sqrt(naive_mse))
            else:
                theils_u = 1.0
        else:
            theils_u = 1.0

        return {
            'mae': round(mae, 4),
            'rmse': round(rmse, 4),
            'mape': round(mape, 2),
            'directional_accuracy': round(directional_accuracy, 1),
            'theils_u': round(theils_u, 4),
            'count': n
        }

    @staticmethod
    def backtest_walk_forward(
        historical_data: np.ndarray,
        forecast_fn,
        horizon: int = 5,
        window_size: int = 60,
        step_size: int = 5,
        min_train_size: int = 30
    ) -> BacktestResult:
        """
        Perform walk-forward backtesting.

        For each step, trains on [i: i+window_size], predicts next [horizon] days,
        compares with actuals from [i+window_size : i+window_size+horizon].

        Args:
            historical_data: (N, 5) OHLCV numpy array
            forecast_fn: Callable that takes (train_data, horizon) -> list of predictions
            horizon: Forecast horizon in days
            window_size: Training window size
            step_size: Step size for rolling window
            min_train_size: Minimum training data required

        Returns:
            BacktestResult with aggregated metrics
        """
        if len(historical_data) < min_train_size + horizon:
            logger.warning("Insufficient data for backtesting: %d rows", len(historical_data))
            return BacktestResult(symbol='unknown', model_name='unknown', horizon=horizon)

        all_errors = []
        all_actuals = []
        all_predictions = []

        total_steps = (len(historical_data) - window_size - horizon) // step_size + 1

        for start_idx in range(0, len(historical_data) - window_size - horizon + 1, step_size):
            train_end = start_idx + window_size
            test_start = train_end
            test_end = min(test_start + horizon, len(historical_data))

            train_data = historical_data[start_idx:train_end]
            actual_future = historical_data[test_start:test_end, 3]  # Close column

            if len(actual_future) < 1:
                continue

            try:
                predictions = forecast_fn(train_data, len(actual_future))

                if isinstance(predictions, dict):
                    preds = predictions.get('predictions', [])
                    if preds and isinstance(preds[0], dict):
                        pred_values = [p.get('predicted_price', p.get('price', 0)) for p in preds[:len(actual_future)]]
                    else:
                        pred_values = preds[:len(actual_future)]
                elif isinstance(predictions, list):
                    pred_values = predictions[:len(actual_future)]
                else:
                    continue

                pred_values = np.asarray(pred_values, dtype=np.float64).flatten()
                actual_values = np.asarray(actual_future, dtype=np.float64).flatten()

                # Ensure same length
                min_len = min(len(pred_values), len(actual_values))
                pred_values = pred_values[:min_len]
                actual_values = actual_values[:min_len]

                if min_len > 0:
                    all_errors.extend((pred_values - actual_values).tolist())
                    all_actuals.extend(actual_values.tolist())
                    all_predictions.extend(pred_values.tolist())

            except Exception as e:
                logger.warning(f"Backtest step failed at index {start_idx}: {e}")
                continue

        if not all_actuals:
            return BacktestResult(symbol='unknown', model_name='unknown', horizon=horizon)

        all_actuals_arr = np.array(all_actuals)
        all_predictions_arr = np.array(all_predictions)

        metrics = ModelEvaluator.compute_metrics(all_actuals_arr, all_predictions_arr)

        return BacktestResult(
            symbol='unknown',
            model_name='unknown',
            horizon=horizon,
            mae=metrics['mae'],
            rmse=metrics['rmse'],
            mape=metrics['mape'],
            directional_accuracy=metrics['directional_accuracy'],
            theils_u=metrics['theils_u'],
            num_predictions=metrics['count'],
            errors=all_errors
        )

    @staticmethod
    def calculate_performance_score(metrics: Dict[str, float]) -> float:
        """
        Convert backtest metrics into a single performance score (0.0 to 1.0).

        Higher is better. Combines directional accuracy (weight 0.4),
        inverse MAPE (weight 0.3), and inverse Theil's U (weight 0.3).

        Args:
            metrics: Dictionary from compute_metrics()

        Returns:
            Performance score between 0.0 and 1.0
        """
        if metrics.get('count', 0) < 5:
            return 0.5  # Not enough data, neutral score

        score = 0.0
        total_weight = 0.0

        # Directional accuracy (0.0 - 1.0)
        dir_acc = metrics.get('directional_accuracy', 50) / 100.0
        score += dir_acc * 0.4
        total_weight += 0.4

        # Inverse MAPE (lower MAPE → higher score)
        mape = metrics.get('mape', 100)
        if mape > 0:
            mape_score = max(0.0, 1.0 - mape / 50.0)  # MAPE of 50% → score 0
            score += mape_score * 0.3
        else:
            score += 0.3
        total_weight += 0.3

        # Inverse Theil's U (U < 1 → better than naive)
        theils_u = metrics.get('theils_u', 1.0)
        if theils_u > 0:
            u_score = max(0.0, 1.0 - theils_u / 2.0)  # U=2 → score 0
            score += u_score * 0.3
        else:
            score += 0.3
        total_weight += 0.3

        # Normalize
        if total_weight > 0:
            score /= total_weight

        return round(max(0.0, min(1.0, score)), 4)

    @staticmethod
    def evaluate_forecast_accuracy(
        forecast_predictions: List[Dict],
        actual_prices: List[float]
    ) -> Dict[str, float]:
        """
        Evaluate a single forecast against actual observed prices.

        Args:
            forecast_predictions: List of {'predicted_price': x, ...} dicts
            actual_prices: List of actual closing prices (same length)

        Returns:
            Metrics dictionary
        """
        if not forecast_predictions or not actual_prices:
            return {'mae': 0, 'rmse': 0, 'mape': 0, 'directional_accuracy': 0}

        pred_values = []
        for p in forecast_predictions:
            if isinstance(p, dict):
                pred_values.append(p.get('predicted_price', p.get('price', 0)))
            else:
                pred_values.append(float(p))

        min_len = min(len(pred_values), len(actual_prices))
        pred_values = pred_values[:min_len]
        actual_values = actual_prices[:min_len]

        return ModelEvaluator.compute_metrics(
            np.array(actual_values),
            np.array(pred_values)
        )


async def run_model_evaluation(
    forecaster,
    symbol: str,
    historical_data: np.ndarray,
    horizon: int = 5
) -> Dict[str, Dict]:
    """
    Evaluate all models in the ensemble and return per-model metrics.

    Args:
        forecaster: EnsembleForecaster instance
        symbol: Ticker symbol
        historical_data: (N, 5) OHLCV numpy array
        horizon: Evaluation horizon

    Returns:
        Dict mapping model_name -> metrics dict
    """
    results = {}

    # Evaluate Prophet (always runs)
    try:
        bt_result = ModelEvaluator.backtest_walk_forward(
            historical_data=historical_data,
            forecast_fn=forecaster._prophet_forecast,
            horizon=horizon
        )
        metrics = {
            'mae': bt_result.mae,
            'rmse': bt_result.rmse,
            'mape': bt_result.mape,
            'directional_accuracy': bt_result.directional_accuracy,
            'theils_u': bt_result.theils_u,
            'count': bt_result.num_predictions
        }
        score = ModelEvaluator.calculate_performance_score(metrics)
        metrics['performance_score'] = score
        results['prophet'] = metrics

        # Update ensemble weights
        forecaster.update_model_performance('prophet', score)
        logger.info(f"Prophet evaluation score: {score:.3f} (dir_acc={bt_result.directional_accuracy:.1f}%, mape={bt_result.mape:.1f}%)")

    except Exception as e:
        logger.warning(f"Prophet evaluation failed: {e}")

    return results