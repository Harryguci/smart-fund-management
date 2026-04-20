import torch
import torch.nn as nn
from transformers import TimeSeriesTransformerConfig, TimeSeriesTransformerModel
import numpy as np
from typing import Dict, List, Optional, Tuple
import logging

logger = logging.getLogger(__name__)


class TimeSeriesTransformerForecaster:
    """
    Time Series Transformer for price forecasting using Hugging Face.
    
    This model leverages the Transformer architecture specifically designed
    for time series forecasting, providing better long-term dependency modeling
    compared to traditional LSTM approaches.
    """
    
    def __init__(
        self,
        model_name: str = "huggingface/ts-transformer-forecast",
        prediction_length: int = 30,
        context_length: int = 60,
        device: str = "cpu"
    ):
        self.prediction_length = prediction_length
        self.context_length = context_length
        self.device = device
        
        # Initialize transformer config
        self.config = TimeSeriesTransformerConfig(
            prediction_length=prediction_length,
            context_length=context_length,
            encoder_layers=4,
            decoder_layers=4,
            encoder_attention_heads=4,
            decoder_attention_heads=4,
            encoder_ffn_dim=128,
            decoder_ffn_dim=128,
            dropout=0.1,
            activation_function="gelu"
        )
        
        # Initialize model
        self.model = TimeSeriesTransformerModel.from_pretrained(
            model_name,
            config=self.config,
            ignore_mismatched_sizes=True
        ).to(device)
        
        logger.info(f"Time Series Transformer initialized on {device}")
    
    def prepare_input(
        self,
        price_data: np.ndarray,
        static_features: Optional[np.ndarray] = None
    ) -> Dict[str, torch.Tensor]:
        """
        Prepare input tensors for the transformer model.
        
        Args:
            price_data: Historical price data of shape (sequence_length, features)
            static_features: Optional static features (e.g., sector, market cap)
            
        Returns:
            Dictionary of input tensors
        """
        # Normalize input data
        normalized = self._normalize(price_data)
        
        # Create past values tensor
        past_values = torch.FloatTensor(normalized).unsqueeze(0).to(self.device)
        
        # Create time indices
        past_time_features = self._create_time_features(len(price_data))
        future_time_features = self._create_time_features(self.prediction_length, start=len(price_data))
        
        input_dict = {
            "past_values": past_values,
            "past_time_features": past_time_features.unsqueeze(0).to(self.device),
            "future_time_features": future_time_features.unsqueeze(0).to(self.device),
            "past_observed_values": torch.ones_like(past_values)
        }
        
        if static_features is not None:
            input_dict["static_categorical_features"] = torch.LongTensor(static_features).unsqueeze(0).to(self.device)
            input_dict["static_real_features"] = torch.FloatTensor(static_features).unsqueeze(0).to(self.device)
        
        return input_dict
    
    def forecast(
        self,
        price_data: np.ndarray,
        num_samples: int = 100,
        static_features: Optional[np.ndarray] = None
    ) -> Dict[str, np.ndarray]:
        """
        Generate probabilistic forecasts.
        
        Args:
            price_data: Historical price data
            num_samples: Number of Monte Carlo samples for uncertainty
            static_features: Optional static features
            
        Returns:
            Dictionary with forecast statistics
        """
        input_dict = self.prepare_input(price_data, static_features)
        
        # Generate forecasts
        with torch.no_grad():
            outputs = self.model(**input_dict)
            
        # Extract predictions
        prediction_samples = outputs.prediction_samples.cpu().numpy()
        
        # Calculate statistics
        mean_forecast = np.mean(prediction_samples, axis=0)
        std_forecast = np.std(prediction_samples, axis=0)
        
        # Calculate confidence intervals
        lower_95 = np.percentile(prediction_samples, 2.5, axis=0)
        upper_95 = np.percentile(prediction_samples, 97.5, axis=0)
        
        return {
            "mean_forecast": mean_forecast,
            "std_forecast": std_forecast,
            "lower_95": lower_95,
            "upper_95": upper_95,
            "prediction_samples": prediction_samples
        }
    
    def _normalize(self, data: np.ndarray) -> np.ndarray:
        """Normalize data to zero mean and unit variance."""
        mean = np.mean(data, axis=0)
        std = np.std(data, axis=0)
        std[std == 0] = 1  # Avoid division by zero
        return (data - mean) / std
    
    def _create_time_features(self, length: int, start: int = 0) -> torch.Tensor:
        """Create time feature tensors (age, time index, etc.)."""
        time_indices = np.arange(start, start + length).reshape(-1, 1)
        
        # Add multiple time features
        features = [
            time_indices / 365,  # Age in years
            np.sin(2 * np.pi * time_indices / 365),  # Seasonal component
            np.cos(2 * np.pi * time_indices / 365),  # Seasonal component
            np.sin(2 * np.pi * time_indices / 30),   # Monthly component
            np.cos(2 * np.pi * time_indices / 30),   # Monthly component
        ]
        
        return torch.FloatTensor(np.concatenate(features, axis=1))
    
    def train(
        self,
        train_data: List[np.ndarray],
        val_data: Optional[List[np.ndarray]] = None,
        epochs: int = 100,
        batch_size: int = 32,
        learning_rate: float = 1e-3
    ):
        """
        Fine-tune the model on custom data.
        
        Args:
            train_data: List of training sequences
            val_data: Optional validation sequences
            epochs: Number of training epochs
            batch_size: Training batch size
            learning_rate: Learning rate
        """
        from transformers import Trainer, TrainingArguments
        
        # Prepare dataset
        train_dataset = TimeSeriesDataset(train_data, self.context_length, self.prediction_length)
        val_dataset = TimeSeriesDataset(val_data, self.context_length, self.prediction_length) if val_data else None
        
        # Training arguments
        training_args = TrainingArguments(
            output_dir="./models/time-series-transformer",
            per_device_train_batch_size=batch_size,
            per_device_eval_batch_size=batch_size,
            num_train_epochs=epochs,
            learning_rate=learning_rate,
            evaluation_strategy="epoch" if val_dataset else "no",
            save_strategy="epoch",
            logging_dir="./logs",
            logging_steps=10,
            load_best_model_at_end=True,
        )
        
        # Initialize trainer
        trainer = Trainer(
            model=self.model,
            args=training_args,
            train_dataset=train_dataset,
            eval_dataset=val_dataset,
        )
        
        # Train
        logger.info("Starting training...")
        trainer.train()
        
        # Save model
        trainer.save_model("./models/time-series-transformer")
        logger.info("Training completed and model saved")


class TimeSeriesDataset(torch.utils.data.Dataset):
    """PyTorch Dataset for time series data."""
    
    def __init__(
        self,
        data: List[np.ndarray],
        context_length: int,
        prediction_length: int
    ):
        self.data = data
        self.context_length = context_length
        self.prediction_length = prediction_length
        
        # Create windows
        self.windows = []
        for series in data:
            for i in range(len(series) - context_length - prediction_length + 1):
                context = series[i:i + context_length]
                target = series[i + context_length:i + context_length + prediction_length]
                self.windows.append((context, target))
    
    def __len__(self):
        return len(self.windows)
    
    def __getitem__(self, idx):
        context, target = self.windows[idx]
        return {
            "past_values": torch.FloatTensor(context),
            "future_values": torch.FloatTensor(target)
        }