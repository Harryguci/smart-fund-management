import torch
import torch.nn as nn
import numpy as np
from typing import Tuple, Optional
import logging

logger = logging.getLogger(__name__)


class PriceLSTMModel(nn.Module):
    """
    LSTM neural network for price forecasting.
    
    Architecture:
    - Input: 60 days of OHLCV + technical indicators
    - Layers: 2-3 LSTM layers with dropout
    - Output: Next 5, 10, 20 days predictions
    - Confidence intervals via Monte Carlo dropout
    """
    
    def __init__(
        self,
        input_size: int = 20,  # OHLCV + technical indicators
        hidden_size: int = 64,
        num_layers: int = 2,
        output_size: int = 1,
        dropout: float = 0.2,
        bidirectional: bool = False
    ):
        super(PriceLSTMModel, self).__init__()
        
        self.hidden_size = hidden_size
        self.num_layers = num_layers
        
        # LSTM layers
        self.lstm = nn.LSTM(
            input_size=input_size,
            hidden_size=hidden_size,
            num_layers=num_layers,
            batch_first=True,
            dropout=dropout if num_layers > 1 else 0,
            bidirectional=bidirectional
        )
        
        # Attention mechanism
        self.attention = nn.MultiheadAttention(
            embed_dim=hidden_size,
            num_heads=4,
            dropout=dropout
        )
        
        # Fully connected layers
        self.fc1 = nn.Linear(hidden_size, 32)
        self.fc2 = nn.Linear(32, output_size)
        
        # Dropout
        self.dropout = nn.Dropout(dropout)
        
        # Activation
        self.relu = nn.ReLU()
        
    def forward(self, x: torch.Tensor) -> torch.Tensor:
        """
        Forward pass through the network.
        
        Args:
            x: Input tensor of shape (batch_size, sequence_length, input_size)
            
        Returns:
            Output tensor of shape (batch_size, output_size)
        """
        # LSTM forward pass
        lstm_out, (h_n, c_n) = self.lstm(x)
        
        # Apply attention
        lstm_out = lstm_out.permute(1, 0, 2)  # (seq_len, batch, hidden)
        attn_out, _ = self.attention(lstm_out, lstm_out, lstm_out)
        attn_out = attn_out.permute(1, 0, 2)  # (batch, seq_len, hidden)
        
        # Take the last output
        out = attn_out[:, -1, :]
        
        # Fully connected layers
        out = self.dropout(out)
        out = self.relu(self.fc1(out))
        out = self.dropout(out)
        out = self.fc2(out)
        
        return out
    
    def predict_with_uncertainty(
        self, 
        x: torch.Tensor, 
        num_samples: int = 50
    ) -> Tuple[torch.Tensor, torch.Tensor]:
        """
        Predict with uncertainty estimation using Monte Carlo dropout.
        
        Args:
            x: Input tensor
            num_samples: Number of forward passes for uncertainty estimation
            
        Returns:
            Tuple of (mean_prediction, uncertainty)
        """
        self.train()  # Enable dropout for uncertainty estimation
        
        predictions = []
        for _ in range(num_samples):
            with torch.no_grad():
                pred = self.forward(x)
                predictions.append(pred)
        
        predictions = torch.stack(predictions)
        mean_pred = predictions.mean(dim=0)
        uncertainty = predictions.std(dim=0)
        
        self.eval()  # Back to evaluation mode
        
        return mean_pred, uncertainty
    
    def save_model(self, path: str):
        """Save model weights to file."""
        torch.save(self.state_dict(), path)
        logger.info(f"Model saved to {path}")
    
    def load_model(self, path: str, device: str = "cpu"):
        """Load model weights from file."""
        self.load_state_dict(torch.load(path, map_location=device))
        self.to(device)
        self.eval()
        logger.info(f"Model loaded from {path}")


class PriceLSTMForecaster:
    """
    High-level forecaster using the LSTM model.
    """
    
    def __init__(self, model_path: Optional[str] = None, device: str = "cpu"):
        self.device = device
        self.model = PriceLSTMModel().to(device)
        
        if model_path:
            self.model.load_model(model_path, device)
    
    def prepare_features(
        self, 
        price_data: np.ndarray, 
        technical_indicators: Optional[np.ndarray] = None
    ) -> torch.Tensor:
        """
        Prepare features for the model.
        
        Args:
            price_data: Array of shape (sequence_length, 5) for OHLCV
            technical_indicators: Optional array of additional indicators
            
        Returns:
            Tensor ready for model input
        """
        # Normalize price data
        normalized_prices = self._normalize_prices(price_data)
        
        # Combine with technical indicators if provided
        if technical_indicators is not None:
            features = np.concatenate([normalized_prices, technical_indicators], axis=1)
        else:
            features = normalized_prices
        
        # Convert to tensor and add batch dimension
        features_tensor = torch.FloatTensor(features).unsqueeze(0).to(self.device)
        
        return features_tensor
    
    def forecast(
        self, 
        price_data: np.ndarray,
        technical_indicators: Optional[np.ndarray] = None,
        horizon: int = 30,
        include_confidence: bool = True
    ) -> dict:
        """
        Generate price forecast.
        
        Args:
            price_data: Historical price data
            technical_indicators: Optional technical indicators
            horizon: Forecast horizon in days
            include_confidence: Whether to include confidence intervals
            
        Returns:
            Dictionary with forecast results
        """
        # Prepare features
        features = self.prepare_features(price_data, technical_indicators)
        
        # Generate forecast
        with torch.no_grad():
            if include_confidence:
                mean_pred, uncertainty = self.model.predict_with_uncertainty(features)
                mean_pred = mean_pred.cpu().numpy()
                uncertainty = uncertainty.cpu().numpy()
            else:
                mean_pred = self.model(features).cpu().numpy()
                uncertainty = None
        
        # Generate predictions for each day in horizon
        predictions = []
        current_price = price_data[-1, 3]  # Last close price
        
        for i in range(horizon):
            # Simple extrapolation for multi-day forecast
            daily_change = mean_pred[0, 0] / horizon
            predicted_price = current_price * (1 + daily_change * (i + 1))
            
            pred_dict = {
                "day": i + 1,
                "predicted_price": float(predicted_price)
            }
            
            if uncertainty is not None:
                confidence_width = float(uncertainty[0, 0]) * (i + 1) * 0.1
                pred_dict["confidence_lower"] = float(predicted_price * (1 - confidence_width))
                pred_dict["confidence_upper"] = float(predicted_price * (1 + confidence_width))
            
            predictions.append(pred_dict)
        
        return {
            "predictions": predictions,
            "model_version": "v1.0.0",
            "confidence_score": float(1 - uncertainty.mean()) if uncertainty is not None else 0.75
        }
    
    def _normalize_prices(self, price_data: np.ndarray) -> np.ndarray:
        """Normalize price data to 0-1 range."""
        # Simple min-max normalization
        min_vals = price_data.min(axis=0)
        max_vals = price_data.max(axis=0)
        
        # Avoid division by zero
        range_vals = max_vals - min_vals
        range_vals[range_vals == 0] = 1
        
        normalized = (price_data - min_vals) / range_vals
        
        return normalized