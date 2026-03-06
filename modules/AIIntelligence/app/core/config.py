from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=".env", case_sensitive=True)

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

    # Database
    DATABASE_URL: str
    DATABASE_POOL_SIZE: int = 20
    DATABASE_MAX_OVERFLOW: int = 0

    # Redis
    REDIS_URL: str
    CACHE_TTL: int = 3600

    # RabbitMQ
    RABBITMQ_URL: str
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"

    # JWT
    JWT_ALGORITHM: str = "RS256"
    JWT_AUDIENCE: str = "SFMS.ApiGateway"
    AUTH_SERVER_URL: str

    # External APIs
    ALPHA_VANTAGE_API_KEY: str
    NEWSAPI_KEY: str

    # ML Model
    MODEL_NAME: str = "ProsusAI/finbert"
    MODEL_DEVICE: str = "cpu"
    BATCH_SIZE: int = 16

    # Celery
    CELERY_BROKER_URL: str
    CELERY_RESULT_BACKEND: str


settings = Settings()
