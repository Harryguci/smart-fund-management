import numpy as np
from typing import Dict, List, Optional, Tuple
import logging
from datetime import datetime, timedelta

logger = logging.getLogger(__name__)


class EnsembleForecaster:
    """
    Ensemble forecaster that combines multiple ML models for robust predictions.
    
    This class implements a weighted ensemble approach combining:
    1. LSTM Neural Network (technical patterns)
    2. Time Series Transformer (long-term dependencies)
    3. DeepSeek LLM (qualitative analysis)
    4. Prophet (trend + seasonality)
    
    The ensemble uses adaptive weighting based on recent model performance
    and market conditions.
    """
    
    def __init__(
        self,
        lstm_model_path: Optional[str] = None,
        transformer_model_name: str = "huggingface/ts-transformer-forecast",
        deepseek_model_name: str = "deepseek-v4-flash",
        device: str = "cpu"
    ):
        self.device = device
        self.lstm_model = None
        self.transformer_model = None
        self.deepseek_model = None
        
        # Model weights (will be dynamically adjusted)
        self.weights = {
            'lstm': 0.30,
            'transformer': 0.30,
            'deepseek': 0.25,
            'prophet': 0.15
        }
        
        # Model configuration
        self.lstm_model_path = lstm_model_path
        self.transformer_model_name = transformer_model_name
        self.deepseek_model_name = deepseek_model_name
        
        # Performance tracking
        self.model_performance = {
            'lstm': {'accuracy': 0.7, 'last_updated': datetime.utcnow()},
            'transformer': {'accuracy': 0.7, 'last_updated': datetime.utcnow()},
            'deepseek': {'accuracy': 0.65, 'last_updated': datetime.utcnow()},
            'prophet': {'accuracy': 0.6, 'last_updated': datetime.utcnow()}
        }
        
        logger.info("Ensemble Forecaster initialized")
    
    def initialize_models(self):
        """Initialize all ML models."""
        try:
            # Initialize LSTM
            from app.ml.price_lstm import PriceLSTMForecaster
            self.lstm_model = PriceLSTMForecaster(
                model_path=self.lstm_model_path,
                device=self.device
            )
            logger.info("LSTM model initialized")
        except Exception as e:
            logger.warning(f"Failed to initialize LSTM: {e}")
        
        try:
            # Initialize Time Series Transformer
            from app.ml.time_series_transformer import TimeSeriesTransformerForecaster
            self.transformer_model = TimeSeriesTransformerForecaster(
                model_name=self.transformer_model_name,
                device=self.device
            )
            logger.info("Time Series Transformer initialized")
        except Exception as e:
            logger.warning(f"Failed to initialize Transformer: {e}")
        
        try:
            # Initialize DeepSeek forecaster
            from app.ml.vllm_forecaster import DeepSeekForecaster
            self.deepseek_model = DeepSeekForecaster(
                model_name=self.deepseek_model_name,
                device=self.device
            )
            logger.info("DeepSeek forecaster initialized")
        except Exception as e:
            logger.warning(f"Failed to initialize DeepSeek forecaster: {e}")
    
    def forecast(
        self,
        symbol: str,
        historical_data: np.ndarray,
        technical_indicators: Optional[np.ndarray] = None,
        sentiment_data: Optional[Dict] = None,
        fundamental_data: Optional[Dict] = None,
        horizon: int = 30,
        include_confidence: bool = True
    ) -> Dict:
        """
        Generate ensemble forecast combining all available models.
        
        Args:
            symbol: Stock ticker symbol
            historical_data: Historical price data (OHLCV)
            technical_indicators: Optional technical indicators
            sentiment_data: Market sentiment data
            fundamental_data: Company fundamental data
            horizon: Forecast horizon in days
            include_confidence: Whether to include confidence intervals
            
        Returns:
            Dictionary with ensemble forecast results
        """
        forecasts = {}
        current_price = historical_data[-1, 3] if len(historical_data.shape) > 1 else historical_data[-1]
        
        # 1. LSTM Forecast
        if self.lstm_model:
            try:
                lstm_forecast = self.lstm_model.forecast(
                    historical_data,
                    technical_indicators,
                    horizon,
                    include_confidence
                )
                forecasts['lstm'] = lstm_forecast
            except Exception as e:
                logger.warning(f"LSTM forecast failed: {e}")
        
        # 2. Transformer Forecast
        if self.transformer_model:
            try:
                transformer_forecast = self.transformer_model.forecast(
                    historical_data,
                    static_features=None
                )
                forecasts['transformer'] = transformer_forecast
            except Exception as e:
                logger.warning(f"Transformer forecast failed: {e}")
        
        # 3. DeepSeek LLM Forecast
        if self.deepseek_model:
            try:
                # Prepare historical data for LLM
                hist_dict = {
                    'current_price': float(current_price),
                    'high_60d': float(np.max(historical_data[:, 1])),
                    'low_60d': float(np.min(historical_data[:, 2])),
                    'avg_volume': float(np.mean(historical_data[:, 4])) if historical_data.shape[1] > 4 else 0,
                    'ma_50': float(np.mean(historical_data[-50:, 3])),
                    'ma_200': float(np.mean(historical_data[-200:, 3])) if len(historical_data) >= 200 else None,
                    'rsi': self._calculate_rsi(historical_data[:, 3]),
                    'macd': self._calculate_macd(historical_data[:, 3])
                }
                
                deepseek_forecast = self.deepseek_model.generate_forecast(
                    symbol,
                    hist_dict,
                    sentiment_data,
                    fundamental_data,
                    horizon
                )
                forecasts['deepseek'] = deepseek_forecast
            except Exception as e:
                logger.warning(f"DeepSeek forecast failed: {e}")
        
        # 4. Prophet Forecast (simplified)
        try:
            prophet_forecast = self._prophet_forecast(historical_data, horizon)
            forecasts['prophet'] = prophet_forecast
        except Exception as e:
            logger.warning(f"Prophet forecast failed: {e}")
        
        # Combine forecasts using adaptive weights
        ensemble_result = self._combine_forecasts(forecasts, current_price, horizon)
        
        return ensemble_result
    
    def _combine_forecasts(
        self,
        forecasts: Dict,
        current_price: float,
        horizon: int
    ) -> Dict:
        """
        Combine individual model forecasts using adaptive weighting.
        
        Args:
            forecasts: Dictionary of model forecasts
            current_price: Current stock price
            horizon: Forecast horizon
            
        Returns:
            Combined ensemble forecast
        """
        # Calculate adaptive weights based on recent performance
        adaptive_weights = self._calculate_adaptive_weights()
        
        # Combine predictions
        combined_predictions = []
        total_weight = 0
        
        for model_name, forecast in forecasts.items():
            weight = adaptive_weights.get(model_name, 0)
            if weight > 0 and forecast:
                # Extract predictions
                if 'predictions' in forecast:
                    predictions = [p['predicted_price'] for p in forecast['predictions']]
                elif 'forecasts' in forecast:
                    predictions = [f['price'] for f in forecast['forecasts']]
                elif 'mean_forecast' in forecast:
                    predictions = forecast['mean_forecast'].tolist()
                else:
                    continue
                
                # Weight predictions
                weighted_predictions = [p * weight for p in predictions[:horizon]]
                
                if not combined_predictions:
                    combined_predictions = weighted_predictions
                else:
                    combined_predictions = [
                        c + w for c, w in zip(combined_predictions, weighted_predictions)
                    ]
                
                total_weight += weight
        
        # Normalize by total weight
        if total_weight > 0:
            combined_predictions = [p / total_weight for p in combined_predictions]
        else:
            # Fallback to simple average
            combined_predictions = [current_price] * horizon
        
        # Generate predictions with dates
        predictions = []
        for i, pred in enumerate(combined_predictions[:horizon]):
            forecast_date = datetime.utcnow() + timedelta(days=i+1)
            predictions.append({
                'date': forecast_date.isoformat(),
                'predicted_price': round(float(pred), 2),
                'confidence_lower': round(float(pred * 0.95), 2) if i < 7 else round(float(pred * 0.90), 2),
                'confidence_upper': round(float(pred * 1.05), 2) if i < 7 else round(float(pred * 1.10), 2)
            })
        
        # Calculate overall confidence
        confidence = self._calculate_ensemble_confidence(forecasts, adaptive_weights)
        
        return {
            'symbol': 'Unknown',
            'current_price': float(current_price),
            'predictions': predictions,
            'model_version': 'ensemble-v1.0.0',
            'generated_at': datetime.utcnow().isoformat(),
            'confidence_score': confidence,
            'models_used': list(forecasts.keys()),
            'model_weights': adaptive_weights
        }
    
    def _calculate_adaptive_weights(self) -> Dict[str, float]:
        """
        Calculate adaptive weights based on recent model performance.
        
        Returns:
            Dictionary of model names to weights
        """
        # Get current performance scores
        performance_scores = {}
        for model_name, perf in self.model_performance.items():
            # Decay older performance scores
            days_since_update = (datetime.utcnow() - perf['last_updated']).days
            decay_factor = 0.95 ** days_since_update
            adjusted_score = perf['accuracy'] * decay_factor
            performance_scores[model_name] = adjusted_score
        
        # Normalize to sum to 1
        total = sum(performance_scores.values())
        if total > 0:
            weights = {k: v / total for k, v in performance_scores.items()}
        else:
            weights = self.weights.copy()
        
        return weights
    
    def _calculate_ensemble_confidence(
        self,
        forecasts: Dict,
        weights: Dict[str, float]
    ) -> float:
        """
        Calculate overall confidence score for the ensemble.
        
        Args:
            forecasts: Individual model forecasts
            weights: Model weights
            
        Returns:
            Confidence score between 0 and 1
        """
        # Base confidence from individual model confidences
        confidences = []
        for model_name, forecast in forecasts.items():
            if forecast and 'confidence_score' in forecast:
                confidences.append(forecast['confidence_score'] * weights.get(model_name, 0))
            elif forecast and 'confidence' in forecast:
                confidences.append(forecast['confidence'] * weights.get(model_name, 0))
        
        if confidences:
            return float(np.mean(confidences))
        
        return 0.7  # Default confidence
    
    def update_model_performance(self, model_name: str, accuracy: float):
        """
        Update the performance score for a model.
        
        Args:
            model_name: Name of the model
            accuracy: New accuracy score
        """
        if model_name in self.model_performance:
            # Exponential moving average
            old_accuracy = self.model_performance[model_name]['accuracy']
            alpha = 0.3  # Smoothing factor
            new_accuracy = alpha * accuracy + (1 - alpha) * old_accuracy
            
            self.model_performance[model_name] = {
                'accuracy': new_accuracy,
                'last_updated': datetime.utcnow()
            }
            
            logger.info(f"Updated {model_name} performance: {new_accuracy:.3f}")
    
    def _prophet_forecast(self, historical_data: np.ndarray, horizon: int) -> Dict:
        """
        Forecast using Facebook Prophet for trend + seasonality decomposition.
        
        Falls back to a simplified linear-regression model if Prophet is unavailable.
        """
        try:
            from prophet import Prophet
            import pandas as pd
            
            # Extract closing prices with dates
            if len(historical_data.shape) > 1:
                closes = historical_data[:, 3]  # Close column
            else:
                closes = historical_data
            
            # Build a simple date index (assumes daily data ending today)
            end_date = pd.Timestamp.now().normalize()
            dates = pd.date_range(end=end_date, periods=len(closes), freq='B')
            
            df = pd.DataFrame({
                'ds': dates,
                'y': closes
            }).dropna()
            
            if len(df) < 10:
                return self._simple_trend_forecast(closes, horizon)
            
            # Fit Prophet model
            model = Prophet(
                daily_seasonality=False,
                weekly_seasonality=True,
                yearly_seasonality=False,
                changepoint_prior_scale=0.05,
                interval_width=0.95
            )
            model.fit(df)
            
            # Create future dataframe
            future = model.make_future_dataframe(periods=horizon, freq='B')
            forecast = model.predict(future)
            
            # Extract the forecast horizon
            forecast_tail = forecast.tail(horizon)
            
            predictions = []
            for _, row in forecast_tail.iterrows():
                predictions.append({
                    'predicted_price': round(float(row['yhat']), 2),
                    'confidence_lower': round(float(row['yhat_lower']), 2),
                    'confidence_upper': round(float(row['yhat_upper']), 2)
                })
            
            logger.info("Prophet forecast generated successfully for %d days", horizon)
            
            return {
                'predictions': predictions,
                'confidence_score': 0.75,  # Prophet's built-in uncertainty
                'model_version': 'prophet-v2.0.0'
            }
            
        except ImportError:
            logger.warning("Prophet not installed, using simplified trend forecast. "
                          "Install with: pip install prophet")
            return self._simple_trend_forecast(historical_data, horizon)
        except Exception as e:
            logger.warning(f"Prophet forecast failed: {e}, falling back to trend forecast")
            return self._simple_trend_forecast(historical_data, horizon)
    
    def _simple_trend_forecast(self, historical_data, horizon: int) -> Dict:
        """
        Simplified trend + seasonality fallback when Prophet is unavailable.
        """
        if isinstance(historical_data, np.ndarray) and len(historical_data.shape) > 1:
            prices = historical_data[:, 3]
        elif isinstance(historical_data, np.ndarray):
            prices = historical_data
        else:
            prices = np.array(historical_data)
        
        # Linear trend
        x = np.arange(len(prices))
        coeffs = np.polyfit(x, prices, 1)
        slope = coeffs[0]
        intercept = coeffs[1]
        
        # Standard deviation for confidence bands
        residuals = prices - (slope * x + intercept)
        std_residual = np.std(residuals, ddof=1) if len(residuals) > 2 else 0.5
        std_residual = max(std_residual, 0.01)
        
        last_price = prices[-1]
        predictions = []
        
        for i in range(horizon):
            t = len(prices) + i
            predicted = slope * t + intercept
            predicted = max(0.01, predicted)
            
            # Confidence bands grow with sqrt(time)
            ci_width = 1.96 * std_residual * np.sqrt(i + 1)
            
            predictions.append({
                'predicted_price': round(float(predicted), 2),
                'confidence_lower': round(float(max(0.01, predicted - ci_width)), 2),
                'confidence_upper': round(float(predicted + ci_width), 2)
            })
        
        return {
            'predictions': predictions,
            'confidence_score': 0.6,
            'model_version': 'trend-fallback-v2.0.0'
        }
    
    def _calculate_rsi(self, prices: np.ndarray, period: int = 14) -> float:
        """Calculate RSI indicator."""
        if len(prices) < period + 1:
            return 50.0
        
        deltas = np.diff(prices)
        gains = np.where(deltas > 0, deltas, 0)
        losses = np.where(deltas < 0, -deltas, 0)
        
        avg_gain = np.mean(gains[-period:])
        avg_loss = np.mean(losses[-period:])
        
        if avg_loss == 0:
            return 100.0
        
        rs = avg_gain / avg_loss
        rsi = 100 - (100 / (1 + rs))
        
        return float(rsi)
    
    def _calculate_macd(self, prices: np.ndarray) -> float:
        """Calculate MACD indicator."""
        if len(prices) < 26:
            return 0.0
        
        ema12 = self._ema(prices, 12)
        ema26 = self._ema(prices, 26)
        
        macd = ema12 - ema26
        return float(macd)
    
    def _ema(self, prices: np.ndarray, period: int) -> float:
        """Calculate Exponential Moving Average."""
        multiplier = 2 / (period + 1)
        ema = prices[0]
        
        for price in prices[1:]:
            ema = (price - ema) * multiplier + ema
        
        return float(ema)
