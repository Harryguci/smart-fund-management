"""Application configuration settings."""

from typing import Optional

from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    """Application settings loaded from environment variables."""

    APP_NAME: str = "PredictiveAnalyticsService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"

    HOST: str = "0.0.0.0"
    PORT: int = 8002
    WORKERS: int = 4

    # URL of FundBalanceService for fetching flows (e.g. http://host.docker.internal:44303)
    FUND_BALANCE_SERVICE_URL: Optional[str] = None

    # MarketDataService base URL for EOD benchmark context (e.g. http://localhost:5200 or gateway /api/market-data)
    MARKET_DATA_SERVICE_URL: Optional[str] = None
    MARKET_DATA_EOD_BENCHMARK_SYMBOL: str = "SPY"
    MARKET_DATA_EOD_BENCHMARK_EXCHANGE: Optional[str] = "NYSE"

    # RabbitMQ (optional, for publishing prediction.forecast_updated)
    RABBITMQ_URL: Optional[str] = "amqp://sfms:changeme_rabbit@localhost:5672/sfms"
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"

    # Feature Store (PostgreSQL)
    FEATURE_STORE_DATABASE_URL: str = "postgresql://sfms:changeme_postgres@localhost:5432/SmartFund_ETL"

    # Redis (Real-time data recalibration)
    REDIS_URL: Optional[str] = "redis://localhost:6379/0"

    # Forecast Settings
    DEFAULT_FORECAST_HORIZON: int = 30
    CONFIDENCE_LEVEL: float = 0.95

    class Config:
        env_file = ".env"
        case_sensitive = True


settings = Settings()
