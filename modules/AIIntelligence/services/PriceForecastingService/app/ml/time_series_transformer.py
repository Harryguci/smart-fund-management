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
        prediction_horizon: int = 5,
        context_length: int = 60,
        device: str = "cpu"
    ):
        self.prediction_horizon = prediction_horizon
        self.context_length = context_length
        self.device = device
        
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
        embeddings: np.ndarray
    ) -> Dict[str, np.ndarray]:
        """
        Generate predictions using the transformer model.
        
        Args:
            tech_features: Array of shape (context_length, 6)
            embeddings: Array of shape (context_length, 1024)
            
        Returns:
            Dictionary with forecasts
        """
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