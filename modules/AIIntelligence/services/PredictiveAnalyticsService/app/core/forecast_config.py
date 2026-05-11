"""Deep Learning forecast configuration — hyperparameters & model settings."""

from dataclasses import dataclass, field
from typing import List


@dataclass
class TFTConfig:
    """Temporal Fusion Transformer hyperparameters."""
    # Architecture
    hidden_size: int = 128
    lstm_layers: int = 2
    dropout: float = 0.1
    attention_head_size: int = 4
    max_encoder_length: int = 252          # ~1 trading year
    max_prediction_length: int = 30        # 1-month horizon

    # Training
    batch_size: int = 64
    max_epochs: int = 100
    early_stop_patience: int = 10
    learning_rate: float = 1e-3
    reduce_on_plateau_patience: int = 5
    reduce_on_plateau_factor: float = 0.5
    weight_decay: float = 1e-3

    # Loss
    hidden_continuous_size: int = 64
    output_size: int = 7                   # 7 quantiles: [0.01, 0.025, 0.05, 0.5, 0.95, 0.975, 0.99]
    loss_quantiles: List[float] = field(default_factory=lambda: [0.01, 0.025, 0.05, 0.5, 0.95, 0.975, 0.99])

    # Data
    min_train_samples: int = 504           # minimum 2 years of daily data for TFT training
    val_ratio: float = 0.1
    test_ratio: float = 0.1

    # Feature columns used in the TFT model
    static_categoricals: List[str] = field(default_factory=list)
    static_reals: List[str] = field(default_factory=list)
    time_varying_known_categoricals: List[str] = field(default_factory=lambda: ["day_of_week", "month"])
    time_varying_known_reals: List[str] = field(default_factory=lambda: ["time_idx"])
    time_varying_unknown_reals: List[str] = field(
        default_factory=lambda: [
            "close", "log_return", "volume", "rsi_14", "macd",
            "sentiment_score", "volatility_20d"
        ]
    )

    # Targets
    target: str = "close"
    target_log: bool = True                 # forecast log(close) for better distribution


@dataclass
class PatchTSTConfig:
    """PatchTST hyperparameters (optional secondary model)."""
    patch_len: int = 16
    stride: int = 8
    hidden_size: int = 128
    n_layers: int = 3
    n_heads: int = 4
    dropout: float = 0.1


@dataclass
class EnsembleConfig:
    """Weighted ensemble configuration."""
    tft_weight: float = 0.6
    patchtst_weight: float = 0.3
    statistical_weight: float = 0.1
    min_data_years: int = 2                # minimum data for TFT
    min_data_years_patchtst: int = 1       # minimum data for PatchTST


@dataclass
class TrainingConfig:
    """Training pipeline settings."""
    model_dir: str = "./models"            # directory to save model checkpoints
    trainer_devices: int = 1
    trainer_accelerator: str = "auto"      # "cpu", "gpu", "auto"
    seed: int = 42
    gradient_clip_val: float = 0.1
    log_every_n_steps: int = 10
    limit_train_batches: float = 1.0       # can lower for debugging

    # Retraining schedule
    retrain_cron: str = "0 2 * * 0"        # Sunday 2AM
    retrain_freq_days: int = 7
    min_symbols_for_training: int = 5      # don't bother training with too few symbols


# Singleton instances
TFT = TFTConfig()
PATCH_TST = PatchTSTConfig()
ENSEMBLE = EnsembleConfig()
TRAINING = TrainingConfig()