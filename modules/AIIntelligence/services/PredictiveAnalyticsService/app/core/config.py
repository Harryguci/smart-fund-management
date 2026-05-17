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
    CORS_ORIGINS: list[str] = [
        "http://152.42.254.211:3000",
        "https://152.42.254.211:3000",
        "http://localhost:3000",
        "https://localhost:3000",
        "http://localhost:3001",
        "https://localhost:3001",
    ]

    HOST: str = "0.0.0.0"
    PORT: int = 8002
    WORKERS: int = 4

    # URL of FundBalanceService for fetching flows (e.g. http://host.docker.internal:44303)
    FUND_BALANCE_SERVICE_URL: Optional[str] = None

    # MarketDataService base URL for EOD benchmark context (e.g. http://localhost:5200 or gateway /api/market-data)
    MARKET_DATA_SERVICE_URL: Optional[str] = None
    
    # Sentiment Analysis Service URL
    SENTIMENT_ANALYSIS_SERVICE_URL: str = "http://sfms-sentiment-api:8000/api/v1"
    MARKET_DATA_EOD_BENCHMARK_SYMBOL: str = "SPY"
    MARKET_DATA_EOD_BENCHMARK_EXCHANGE: Optional[str] = "NYSE"
    
    # PriceForecastingService URL for ML ensemble forecasts
    PRICE_FORECASTING_SERVICE_URL: Optional[str] = "http://localhost:8005"
    
    # Toggle to use ML ensemble forecast instead of statistical model
    USE_ML_ENSEMBLE_FORECAST: bool = True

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

    # LLM Settings
    LLM_PROVIDER: str = "gemini"  # gemini, openai, or fingpt
    GEMINI_API_KEY: Optional[str] = None
    OPENAI_API_KEY: Optional[str] = None
    LLM_MODEL: str = "gemini-3.1-flash-lite"  # or gpt-4o, gemini-1.5-pro, gemini-2.0-flash
    FINGPT_LLM_BASE_URL: Optional[str] = None
    FINGPT_LLM_API_KEY: Optional[str] = None
    FINGPT_LLM_MODEL: str = "FinGPT-forecast"
    LLM_TEMPERATURE: float = 0.2
    LLM_MAX_TOKENS: int = 1000

    # Analysis Report Settings
    REPORTS_DIR: str = "./reports"  # Directory to store .docx report files
    ANALYSIS_SCHEDULE_ENABLED: bool = True  # Master toggle for scheduled analysis
    ANALYSIS_SCHEDULE_CRON: str = "0 6 * * 1-5"  # Default: weekdays at 6AM

    class Config:
        env_file = ".env"
        case_sensitive = True


settings = Settings()
