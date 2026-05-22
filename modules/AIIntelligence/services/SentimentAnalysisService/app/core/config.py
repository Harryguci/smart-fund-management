"""Application configuration settings."""

from typing import Optional

from pydantic import field_validator
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    """Application settings loaded from environment variables."""

    # Application
    APP_NAME: str = "SentimentAnalysisService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"
    CORS_ORIGINS: list[str] = [
        "http://152.42.254.211:3000",
        "https://152.42.254.211:3000",
        "http://localhost:3000",
        "https://localhost:3000",
        "http://localhost:3001",
        "https://localhost:3001",
    ]

    # Server
    HOST: str = "0.0.0.0"
    PORT: int = 8000
    WORKERS: int = 4

    # Database
    DATABASE_URL: Optional[str] = None
    FEATURE_STORE_DATABASE_URL: str = "postgresql+asyncpg://sfms:changeme_postgres@localhost:5432/SmartFund_ETL"
    DATABASE_POOL_SIZE: int = 20
    DATABASE_MAX_OVERFLOW: int = 0

    # Redis (optional for Phase 1)
    REDIS_URL: Optional[str] = None
    CACHE_TTL: int = 3600

    # RabbitMQ
    RABBITMQ_URL: str = "amqp://sfms:changeme_rabbit@localhost:5672/sfms"
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"
    RABBITMQ_ENRICHMENT_QUEUE: str = "sentiment.enrichment.requests"

    # JWT (optional for Phase 1)
    JWT_ALGORITHM: str = "RS256"
    JWT_AUDIENCE: str = "SFMS.ApiGateway"
    AUTH_SERVER_URL: Optional[str] = None

    # External APIs (optional for Phase 1)
    ALPHA_VANTAGE_API_KEY: str = "your_key_here"
    NEWSAPI_KEY: str = "your_key_here"

    # News via API gateway (NewsCrawler at /api/news/v1/articles) — used when ETL table is empty
    GATEWAY_NEWS_API_BASE_URL: str = "http://smartfund.ddns.net:5000/api/news/v1"
    GATEWAY_PUBLIC_URL: str = "http://smartfund.ddns.net:5000"

    # ProviderSystem (finance news provider) (optional)
    PROVIDER_SYSTEM_BASE_URL: str = ""
    PROVIDER_SYSTEM_API_KEY: str = ""
    PROVIDER_SYSTEM_TIMEOUT_SECONDS: int = 30
    PROVIDER_SYSTEM_RATE_LIMIT_RPM: int = 60
    PROVIDER_SYSTEM_MAX_SYMBOLS_PER_REQUEST: int = 25
    PROVIDER_SYSTEM_API_KEY_HEADER_NAME: str = "X-API-Key"
    PROVIDER_SYSTEM_TICKER_PATH: str = "/v1/news/by-ticker"
    PROVIDER_SYSTEM_BATCH_PATH: str = "/v1/news/by-tickers"
    PROVIDER_SYSTEM_SEARCH_PATH: str = "/v1/news/search"
    PROVIDER_SYSTEM_NEWS_MODE: str = "ticker"  # ticker | batch

    # LLM (DeepSeek) for admin sentiment explanations
    LLM_PROVIDER: str = "deepseek"
    DEEPSEEK_API_KEY: Optional[str] = None
    DEEPSEEK_BASE_URL: str = "https://api.deepseek.com/v1"
    LLM_MODEL: str = "deepseek-v4-flash"
    LLM_TEMPERATURE: float = 0.3
    LLM_MAX_TOKENS: int = 800
    SENTIMENT_EXPLAIN_DEFAULT_LANGUAGE: str = "vi"

    # ML Model
    MODEL_PROVIDER: str = "finbert"
    MODEL_NAME: str = "ProsusAI/finbert"
    FINGPT_MODEL_NAME: str = ""
    MODEL_DEVICE: str = "cpu"  # or "cuda" if GPU available
    FINGPT_MAX_NEW_TOKENS: int = 96
    FINGPT_TEMPERATURE: float = 0.2
    BATCH_SIZE: int = 16

    # Celery (optional for Phase 1)
    CELERY_BROKER_URL: Optional[str] = None
    CELERY_RESULT_BACKEND: Optional[str] = None

    # Multi-tenancy settings
    TENANT_HEADER_NAME: str = "X-Tenant-Id"
    TENANT_RESOLUTION_ENABLED: bool = True
    DEFAULT_TENANT_ID: str = "default"
    TENANT_ID_VALIDATION_REGEX: str = r"^[a-zA-Z0-9_-]+$"
    DATABASE_TENANT_STRATEGY: str = "shared"
    DATABASE_TENANT_COLUMN: str = "tenant_id"
    REDIS_TENANT_KEY_PREFIX: bool = True
    RABBITMQ_TENANT_ROUTING_KEY: bool = True
    JWT_TENANT_CLAIM: str = "tenant_id"
    PROVIDER_SYSTEM_TENANT_AWARE: bool = False
    MODEL_TENANT_CACHE_DIR: bool = True
    CELERY_TENANT_QUEUE_NAMING: bool = True

    @field_validator(
        "DATABASE_URL",
        "REDIS_URL",
        "RABBITMQ_URL",
        "CELERY_BROKER_URL",
        "CELERY_RESULT_BACKEND",
        "AUTH_SERVER_URL",
        mode="before",
    )
    @classmethod
    def strip_optional_url_strings(cls, v: Optional[str]) -> Optional[str]:
        if v is None or not isinstance(v, str):
            return v
        s = v.strip()
        return s if s else None

    class Config:
        """Pydantic config."""

        env_file = ".env"
        case_sensitive = True


# Create global settings instance
settings = Settings()
