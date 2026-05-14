import os
from pydantic_settings import BaseSettings
from typing import Optional

# Try to import torch, but make it optional for services that don't need it
try:
    import torch
    TORCH_AVAILABLE = True
except ImportError:
    TORCH_AVAILABLE = False
    torch = None  # Create a dummy module


class Settings(BaseSettings):
    """Application settings."""
    
    # App
    APP_NAME: str = "Price Forecasting Service"
    APP_VERSION: str = "1.0.0"
    DEBUG: bool = os.getenv("DEBUG", "False").lower() == "true"
    ENVIRONMENT: str = os.getenv("ENVIRONMENT", "development")
    HOST: str = os.getenv("HOST", "0.0.0.0")
    PORT: int = int(os.getenv("PORT", "8005"))
    WORKERS: int = int(os.getenv("WORKERS", "4"))
    LOG_LEVEL: str = os.getenv("LOG_LEVEL", "INFO")
    
    # Database
    DATABASE_URL: str = os.getenv("DATABASE_URL", "postgresql://user:password@localhost:5432/price_forecasting")
    ETL_DATABASE_URL: str = os.getenv("ETL_DATABASE_URL", "postgresql://sfms:changeme_postgres@localhost:5432/SmartFund_ETL")
    DATABASE_POOL_SIZE: int = int(os.getenv("DATABASE_POOL_SIZE", "10"))
    DATABASE_MAX_OVERFLOW: int = int(os.getenv("DATABASE_MAX_OVERFLOW", "20"))
    
    # Redis
    REDIS_URL: str = os.getenv("REDIS_URL", "redis://localhost:6379/0")
    REDIS_CACHE_TTL: int = int(os.getenv("REDIS_CACHE_TTL", "3600"))  # 1 hour
    
    # RabbitMQ
    RABBITMQ_URL: str = os.getenv("RABBITMQ_URL", "amqp://guest:guest@localhost:5672/")
    RABBITMQ_EXCHANGE: str = os.getenv("RABBITMQ_EXCHANGE", "SFMS.AIIntelligence")

    # Celery
    CELERY_BROKER_URL: str = os.getenv("CELERY_BROKER_URL", os.getenv("REDIS_URL", "redis://localhost:6379/0"))
    CELERY_RESULT_BACKEND: str = os.getenv("CELERY_RESULT_BACKEND", os.getenv("REDIS_URL", "redis://localhost:6379/0"))
    RECOMMENDATION_SCHEDULER_POLL_MINUTES: int = int(os.getenv("RECOMMENDATION_SCHEDULER_POLL_MINUTES", "5"))
    
    # External Services
    SENTIMENT_SERVICE_URL: str = os.getenv("SENTIMENT_SERVICE_URL", "http://localhost:8000")
    MARKET_DATA_SERVICE_URL: str = os.getenv("MARKET_DATA_SERVICE_URL", "http://localhost:8001")
    RAG_SERVICE_URL: str = os.getenv("RAG_SERVICE_URL", "http://localhost:8002")
    
    # Data Pipeline
    DATA_STORAGE_PATH: str = os.getenv("DATA_STORAGE_PATH", "./data")
    ALPHA_VANTAGE_API_KEY: Optional[str] = os.getenv("ALPHA_VANTAGE_API_KEY")
    
    # Authentication
    JWT_PUBLIC_KEY: Optional[str] = os.getenv("JWT_PUBLIC_KEY")
    JWT_ALGORITHM: str = os.getenv("JWT_ALGORITHM", "RS256")
    DEFAULT_TENANT_ID: str = os.getenv("DEFAULT_TENANT_ID", "00000000-0000-0000-0000-000000000000")
    
    # ML Models - Hugging Face
    FINBERT_MODEL_NAME: str = os.getenv("FINBERT_MODEL_NAME", "ProsusAI/finbert")
    LSTM_MODEL_PATH: str = os.getenv("LSTM_MODEL_PATH", "./models/lstm_price_forecast.pth")
    
    # Time Series Transformer
    TRANSFORMER_MODEL_NAME: str = os.getenv("TRANSFORMER_MODEL_NAME", "huggingface/ts-transformer-forecast")
    TRANSFORMER_PREDICTION_LENGTH: int = int(os.getenv("TRANSFORMER_PREDICTION_LENGTH", "30"))
    TRANSFORMER_CONTEXT_LENGTH: int = int(os.getenv("TRANSFORMER_CONTEXT_LENGTH", "60"))
    
    # vLLM Configuration
    VLLM_MODEL_NAME: str = os.getenv("VLLM_MODEL_NAME", "mistralai/Mistral-7B-Instruct-v0.2")
    VLLM_TENSOR_PARALLEL_SIZE: int = int(os.getenv("VLLM_TENSOR_PARALLEL_SIZE", "1"))
    VLLM_MAX_MODEL_LEN: int = int(os.getenv("VLLM_MAX_MODEL_LEN", "2048"))
    VLLM_GPU_MEMORY_UTILIZATION: float = float(os.getenv("VLLM_GPU_MEMORY_UTILIZATION", "0.9"))
    VLLM_ENABLED: bool = os.getenv("VLLM_ENABLED", "False").lower() == "true"
    
    # Device
    @property
    def DEVICE(self) -> str:
        """Get the device to use for ML models, handling missing torch."""
        device_env = os.getenv("DEVICE")
        if device_env:
            return device_env
        if TORCH_AVAILABLE and torch and torch.cuda.is_available():
            return "cuda"
        return "cpu"
    
    # Forecasting
    DEFAULT_FORECAST_HORIZON: int = int(os.getenv("DEFAULT_FORECAST_HORIZON", "30"))
    LSTM_SEQUENCE_LENGTH: int = int(os.getenv("LSTM_SEQUENCE_LENGTH", "60"))
    
    # Ensemble Configuration
    ENSEMBLE_ENABLED: bool = os.getenv("ENSEMBLE_ENABLED", "True").lower() == "true"
    ENSEMBLE_LSTM_WEIGHT: float = float(os.getenv("ENSEMBLE_LSTM_WEIGHT", "0.30"))
    ENSEMBLE_TRANSFORMER_WEIGHT: float = float(os.getenv("ENSEMBLE_TRANSFORMER_WEIGHT", "0.30"))
    ENSEMBLE_VLLM_WEIGHT: float = float(os.getenv("ENSEMBLE_VLLM_WEIGHT", "0.25"))
    ENSEMBLE_PROPHET_WEIGHT: float = float(os.getenv("ENSEMBLE_PROPHET_WEIGHT", "0.15"))
    
    class Config:
        env_file = ".env"
        case_sensitive = True


settings = Settings()
