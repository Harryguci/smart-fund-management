"""Application configuration settings."""

from pydantic_settings import BaseSettings
from typing import Optional


class Settings(BaseSettings):
    """Application settings loaded from environment variables."""

    # Application
    APP_NAME: str = "SentimentAnalysisService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"

    # Server
    HOST: str = "0.0.0.0"
    PORT: int = 8000
    WORKERS: int = 4

    # Database (optional for Phase 1)
    DATABASE_URL: Optional[str] = None
    DATABASE_POOL_SIZE: int = 20
    DATABASE_MAX_OVERFLOW: int = 0

    # Redis (optional for Phase 1)
    REDIS_URL: Optional[str] = None
    CACHE_TTL: int = 3600

    # RabbitMQ (optional for Phase 1)
    RABBITMQ_URL: Optional[str] = None
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"

    # JWT (optional for Phase 1)
    JWT_ALGORITHM: str = "RS256"
    JWT_AUDIENCE: str = "SFMS.ApiGateway"
    AUTH_SERVER_URL: Optional[str] = None

    # External APIs (optional for Phase 1)
    ALPHA_VANTAGE_API_KEY: str = "your_key_here"
    NEWSAPI_KEY: str = "your_key_here"

    # ML Model
    MODEL_NAME: str = "ProsusAI/finbert"
    MODEL_DEVICE: str = "cpu"  # or "cuda" if GPU available
    BATCH_SIZE: int = 16

    # Celery (optional for Phase 1)
    CELERY_BROKER_URL: Optional[str] = None
    CELERY_RESULT_BACKEND: Optional[str] = None

    class Config:
        """Pydantic config."""

        env_file = ".env"
        case_sensitive = True


# Create global settings instance
settings = Settings()
