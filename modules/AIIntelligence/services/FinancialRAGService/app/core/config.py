"""Application configuration settings."""

from typing import Optional

from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    """Application settings loaded from environment variables."""

    APP_NAME: str = "FinancialRAGService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"

    HOST: str = "0.0.0.0"
    PORT: int = 8001
    WORKERS: int = 4

    # Database
    DATABASE_URL: Optional[str] = None

    # Blob storage (local path for PDF files)
    STORAGE_BASE_PATH: str = "./data/documents"

    # OpenAI (embeddings + LLM)
    OPENAI_API_KEY: Optional[str] = None
    RAG_EMBEDDING_MODEL: str = "text-embedding-3-small"
    RAG_LLM_MODEL: str = "gpt-4o-mini"
    RAG_CHUNK_SIZE: int = 512
    RAG_CHUNK_OVERLAP: int = 50
    RAG_TOP_K: int = 5

    # RabbitMQ (optional, for publishing rag.query_completed)
    RABBITMQ_URL: Optional[str] = None
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"

    # Multi-tenancy settings
    TENANT_HEADER_NAME: str = "X-Tenant-Id"
    TENANT_RESOLUTION_ENABLED: bool = True
    DEFAULT_TENANT_ID: str = "default"
    DATABASE_TENANT_STRATEGY: str = "shared"
    STORAGE_TENANT_ISOLATION: bool = True
    RAG_TENANT_NAMESPACE_ENABLED: bool = True
    RABBITMQ_TENANT_ROUTING_KEY: bool = True

    class Config:
        env_file = ".env"
        case_sensitive = True


settings = Settings()
