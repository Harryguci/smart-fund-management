import torch
import torch.nn as nn
import numpy as np
from typing import Dict, List, Optional, Tuple, Any
import logging
import os

from app.ml.models.transformer_model import FinancialTransformer
from app.core.config import settings

logger = logging.getLogger(__name__)

class TimeSeriesTransformerForecaster:
    """
    Wrapper for the custom FinancialTransformer model.
    Handles inference and model management.
    """
    
    def __init__(
        self,
        model_path: Optional[str] = None,
        model_name: Optional[str] = None,
        prediction_horizon: int = 5,
        context_length: int = 60,
        device: str = "cpu"
    ):
        self.prediction_horizon = prediction_horizon
        self.context_length = context_length
        self.device = device
        self.model_name = model_name
        
        # Initialize model architecture
        self.model = FinancialTransformer(
            num_technical_features=6, # RSI, MACD, MACD_S, MACD_H, Sentiment_S, Sentiment_C
            embedding_dim=1024,
            d_model=256,
            prediction_horizon=prediction_horizon
        ).to(device)
        
        if model_path and os.path.exists(model_path):
            try:
                self.model.load_state_dict(torch.load(model_path, map_location=device))
                logger.info(f"Loaded Transformer model from {model_path}")
            except Exception as e:
                logger.error(f"Failed to load model: {e}")
        
        self.model.eval()
        logger.info(f"Financial Transformer initialized on {device}")
    
    def forecast(
        self,
        tech_features: np.ndarray,
        embeddings: Optional[np.ndarray] = None,
        static_features: Optional[np.ndarray] = None,
    ) -> Dict[str, np.ndarray]:
        """
        Generate predictions using the transformer model.
        
        Args:
            tech_features: Either shape (context_length, 6) engineered features
                or raw OHLCV history from the ensemble path.
            embeddings: Optional array of shape (context_length, 1024)
            
        Returns:
            Dictionary with forecasts
        """
        tech_features, embeddings = self._prepare_inputs(tech_features, embeddings, static_features)

        # Convert to tensors
        tech_tensor = torch.FloatTensor(tech_features).unsqueeze(0).to(self.device)
        embed_tensor = torch.FloatTensor(embeddings).unsqueeze(0).to(self.device)
        
        with torch.no_grad():
            predictions = self.model(tech_tensor, embed_tensor)
            
        # Convert to numpy
        forecast = predictions.cpu().numpy().squeeze()
        
        return {
            "mean_forecast": forecast,
            # For simplicity in this iteration, we don't calculate uncertainty metrics
            # though they could be added via MC Dropout or Ensembles.
            "lower_95": forecast * 0.98, 
            "upper_95": forecast * 1.02
        }

    def _prepare_inputs(
        self,
        tech_features: np.ndarray,
        embeddings: Optional[np.ndarray],
        static_features: Optional[np.ndarray],
    ) -> tuple[np.ndarray, np.ndarray]:
        feature_array = np.asarray(tech_features, dtype=np.float32)

        if feature_array.ndim != 2:
            raise ValueError("Expected 2D input for transformer forecaster")

        if embeddings is not None:
            embedding_array = np.asarray(embeddings, dtype=np.float32)
        elif static_features is not None:
            embedding_array = np.asarray(static_features, dtype=np.float32)
        elif feature_array.shape[1] >= 5:
            feature_array, embedding_array = self._build_from_ohlcv(feature_array)
        else:
            embedding_array = np.zeros((feature_array.shape[0], 1024), dtype=np.float32)

        if feature_array.shape[0] > self.context_length:
            feature_array = feature_array[-self.context_length :]
            embedding_array = embedding_array[-self.context_length :]
        elif feature_array.shape[0] < self.context_length:
            pad_rows = self.context_length - feature_array.shape[0]
            feature_array = np.pad(feature_array, ((pad_rows, 0), (0, 0)), mode="edge")
            embedding_array = np.pad(embedding_array, ((pad_rows, 0), (0, 0)), mode="constant")

        if feature_array.shape[1] != 6:
            raise ValueError(f"Transformer expects 6 technical features, received {feature_array.shape[1]}")
        if embedding_array.shape[1] != 1024:
            raise ValueError(f"Transformer expects 1024 embedding features, received {embedding_array.shape[1]}")

        return feature_array, embedding_array

    def _build_from_ohlcv(self, ohlcv: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
        closes = ohlcv[:, 3]
        volumes = ohlcv[:, 4] if ohlcv.shape[1] > 4 else np.zeros(len(ohlcv), dtype=np.float32)
        returns = np.diff(closes, prepend=closes[0])
        momentum = np.tanh(returns / np.maximum(np.abs(closes), 1e-6))
        volume_change = np.tanh(np.diff(volumes, prepend=volumes[0]) / np.maximum(np.abs(volumes) + 1.0, 1.0))
        rolling_mean = self._rolling_mean(closes, window=5)
        rolling_std = self._rolling_std(closes, window=5)
        relative_price = np.where(rolling_mean == 0, 0, (closes - rolling_mean) / np.maximum(np.abs(rolling_mean), 1e-6))

        technical = np.column_stack(
            [
                closes,
                momentum,
                relative_price,
                rolling_std,
                np.tanh(volumes / np.maximum(np.max(np.abs(volumes)), 1.0)),
                volume_change,
            ]
        ).astype(np.float32)

        embeddings = np.zeros((len(ohlcv), 1024), dtype=np.float32)
        embeddings[:, 0] = closes
        embeddings[:, 1] = rolling_mean
        embeddings[:, 2] = rolling_std
        embeddings[:, 3] = volumes
        embeddings[:, 4] = momentum
        embeddings[:, 5] = relative_price
        return technical, embeddings

    def _rolling_mean(self, values: np.ndarray, window: int) -> np.ndarray:
        result = np.zeros(len(values), dtype=np.float32)
        for idx in range(len(values)):
            start = max(0, idx - window + 1)
            result[idx] = float(np.mean(values[start : idx + 1]))
        return result

    def _rolling_std(self, values: np.ndarray, window: int) -> np.ndarray:
        result = np.zeros(len(values), dtype=np.float32)
        for idx in range(len(values)):
            start = max(0, idx - window + 1)
            result[idx] = float(np.std(values[start : idx + 1]))
        return result

    async def train_on_ticker(
        self, 
        features: List[Dict[str, Any]],
        epochs: int = 50,
        batch_size: int = 16,
        lr: float = 1e-4
    ):
        """
        Fine-tune the model on specific ticker data.
        """
        from torch.utils.data import DataLoader
        from app.ml.data.dataset import MultiModalFinancialDataset
        
        dataset = MultiModalFinancialDataset(
            features, 
            window_size=self.context_length, 
            prediction_horizon=self.prediction_horizon
        )
        
        if len(dataset) == 0:
            logger.warning("Dataset is empty, skipping training")
            return

        dataloader = DataLoader(dataset, batch_size=batch_size, shuffle=True)
        optimizer = torch.optim.Adam(self.model.parameters(), lr=lr)
        criterion = nn.MSELoss()
        
        self.model.train()
        for epoch in range(epochs):
            total_loss = 0
            for tech, embed, target in dataloader:
                tech, embed, target = tech.to(self.device), embed.to(self.device), target.to(self.device)
                
                optimizer.zero_grad()
                output = self.model(tech, embed)
                loss = criterion(output, target)
                loss.backward()
                optimizer.step()
                
                total_loss += loss.item()
            
            if (epoch + 1) % 10 == 0:
                logger.info(f"Epoch {epoch+1}/{epochs}, Loss: {total_loss/len(dataloader):.6f}")
        
        self.model.eval()
        logger.info("Training completed")
