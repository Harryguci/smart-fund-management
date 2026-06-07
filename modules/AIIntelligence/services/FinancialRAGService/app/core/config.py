"""Application configuration settings."""

from typing import Literal, Optional

from pydantic import AliasChoices, Field, field_validator
from pydantic_settings import BaseSettings


import os
from pathlib import Path


class Settings(BaseSettings):
    """Application settings loaded from environment variables."""

    APP_NAME: str = "FinancialRAGService"
    APP_VERSION: str = "2.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"

    HOST: str = "0.0.0.0"
    PORT: int = 8001
    WORKERS: int = 4

    # Database
    DATABASE_URL: Optional[str] = Field(
        default=None,
        validation_alias=AliasChoices("DATABASE_URL", "RAG_DATABASE_URL"),
    )
    ETL_DATABASE_URL: Optional[str] = None

    # Blob storage (local path for PDF files)
    STORAGE_BASE_PATH: str = "./data/documents"

    # Distributed ingestion: worker fetches PDFs from the API host when set
    RAG_INTERNAL_API_BASE_URL: Optional[str] = None
    RAG_INTERNAL_SERVICE_KEY: Optional[str] = None
    RAG_INTERNAL_API_TIMEOUT_SECONDS: float = 120.0

    # ──────────────────────────────────────────────────
    # AI provider configuration
    # ──────────────────────────────────────────────────
    LLM_PROVIDER: Literal["self_hosted", "deepseek"] = "deepseek"
    EMBEDDING_PROVIDER: Literal["voyage", "self_hosted"] = "voyage"

    # Self-hosted LLM (OpenAI-compatible endpoint, e.g. vLLM)
    SELF_HOSTED_LLM_BASE_URL: str = "http://localhost:8003/v1"
    SELF_HOSTED_LLM_API_KEY: str = "EMPTY"

    # DeepSeek (direct API via OpenAI-compatible endpoint)
    DEEPSEEK_API_KEY: str = ""
    DEEPSEEK_BASE_URL: str = "https://api.deepseek.com/v1"
    DEEPSEEK_LLM_MODEL: str = "deepseek-v4-flash"

    # Hosted embeddings (VoyageAI)
    VOYAGE_API_KEY: str = ""
    VOYAGE_EMBEDDING_MODEL: str = "voyage-large-2-instruct"
    EMBEDDING_DIMENSION: int = 1024

    # Self-hosted embeddings (OpenAI-compatible)
    SELF_HOSTED_EMBEDDING_BASE_URL: str = "http://localhost:8002/v1"
    SELF_HOSTED_EMBEDDING_API_KEY: str = "EMPTY"
    SELF_HOSTED_EMBEDDING_MODEL: str = "BAAI/bge-m3"

    # Backward compatibility aliases (legacy vLLM/OpenAI-compatible naming)
    VLLM_EMBEDDING_BASE_URL: str = "http://localhost:8002/v1"
    VLLM_LLM_BASE_URL: str = "http://localhost:8003/v1"
    VLLM_API_KEY: str = "EMPTY"

    # Model names (retain for compatibility with existing code paths/tests)
    RAG_EMBEDDING_MODEL: str = "voyage-large-2-instruct"
    RAG_LLM_MODEL: str = "mistralai/Mistral-7B-Instruct-v0.3"
    RAG_LLM_TEMPERATURE: float = 0.1
    RAG_LLM_MAX_TOKENS: int = 2048
    # LLM/embedding HTTP client timeout for a single RAG answer (seconds)
    RAG_LLM_REQUEST_TIMEOUT_SECONDS: float = 3600.0

    # Chunking (token counts when tiktoken splitter is used)
    RAG_CHUNK_SIZE: int = 400
    RAG_CHUNK_OVERLAP: int = 80
    RAG_MIN_CHUNK_CHARS: int = 80
    RAG_PDF_EXTRACTION_MODE: Literal["text", "blocks"] = "text"

    # Retrieval
    RAG_RETRIEVE_K: int = 24
    RAG_TOP_K: int = 10
    RAG_MAX_DISTANCE: float = 0.40
    RAG_MAX_CHUNKS_PER_DOCUMENT: int = 2
    RAG_MAX_CONTEXT_CHARS: int = 40000

    # Structured ETL narratives: optional semantic ranking via question embedding
    ETL_NARRATIVE_SEMANTIC_ENABLED: bool = True
    ETL_NARRATIVE_FETCH_LIMIT: int = 36
    ETL_NARRATIVE_SEMANTIC_TOP_K: int = 8

    # When True, infer document-only Q&A from question text if client did not set focus
    RAG_SERVER_ROUTING_ENABLED: bool = True

    # Language (Vietnamese-first for SmartFund VN documents and users)
    RAG_DEFAULT_LANGUAGE: str = "vi"

    # Web search augmentation for fresh data
    WEB_SEARCH_PROVIDER: Literal["none", "duckduckgo", "brave"] = "duckduckgo"

    # Brave Search API (optional provider)
    BRAVE_API_KEY: str = ""
    BRAVE_SEARCH_BASE_URL: str = "https://api.search.brave.com/res/v1/web/search"
    BRAVE_SEARCH_COUNTRY: str = "US"
    BRAVE_SEARCH_LANGUAGE: str = "en"
    BRAVE_UI_LANGUAGE: str = "en-US"
    BRAVE_SAFESEARCH: str = "strict"
    BRAVE_INCLUDE_EXTRA_SNIPPETS: bool = True
    BRAVE_RESULT_FILTERS: str = "web"

    # DuckDuckGo free provider
    DUCKDUCKGO_BASE_URL: str = "https://html.duckduckgo.com/html/"
    DUCKDUCKGO_SAFESEARCH: str = "moderate"
    WEB_SEARCH_MAX_RESULTS: int = 5
    WEB_SEARCH_TIMEOUT_SECONDS: float = 10.0
    WEB_SEARCH_DATE_RESTRICT: str = "pm"
    WEB_SEARCH_AUTO_FALLBACK: bool = False

    # AI startup readiness
    AI_STARTUP_MAX_WAIT_SECONDS: float = 180.0
    AI_STARTUP_POLL_SECONDS: float = 5.0

    # ──────────────────────────────────────────────────
    # Distributed task queue (Celery + Redis)
    #  Replaces the in-process asyncio.Queue
    # ──────────────────────────────────────────────────
    CELERY_BROKER_URL: str = "redis://localhost:6379/0"
    CELERY_RESULT_BACKEND: str = "redis://localhost:6379/1"
    INGESTION_WORKERS: int = 4  # Celery worker concurrency hint
    CELERY_TASK_SOFT_TIME_LIMIT_SECONDS: int = 1800
    CELERY_TASK_TIME_LIMIT_SECONDS: int = 2100
    RAG_EMBEDDING_BATCH_SIZE: int = 32

    # RabbitMQ (optional, for publishing rag.query_completed)
    RABBITMQ_URL: Optional[str] = None
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"

    # Optional: internal gateway or FundBalance base URL (no trailing path).
    # When set, RAG forwards the caller's Authorization to GET /api/admin/funds/{fundId}
    # so live NAV/AUM/investor counts can augment answers alongside PDF chunks.
    FUND_ADMIN_API_BASE_URL: Optional[str] = None
    FUND_ADMIN_API_TIMEOUT_SECONDS: float = 10.0
    # Gateway or FundBalance base URL for investor certificate positions / wallet.
    FUND_BALANCE_API_BASE_URL: Optional[str] = None
    FUND_BALANCE_API_TIMEOUT_SECONDS: float = 10.0
    TRADING_API_BASE_URL: Optional[str] = None
    TRADING_API_TIMEOUT_SECONDS: float = 10.0
    MARKET_DATA_API_BASE_URL: Optional[str] = None
    MARKET_DATA_API_TIMEOUT_SECONDS: float = 10.0
    NEWS_CRAWLER_API_BASE_URL: Optional[str] = None
    NEWS_CRAWLER_API_TIMEOUT_SECONDS: float = 10.0

    # Optional static instrument master used to resolve company names -> tickers.
    INSTRUMENT_MASTER_JSON_PATH: Optional[str] = None

    # Multi-tenancy settings
    TENANT_HEADER_NAME: str = "X-Tenant-Id"
    TENANT_RESOLUTION_ENABLED: bool = True
    DEFAULT_TENANT_ID: str = "default"
    DATABASE_TENANT_STRATEGY: str = "shared"
    STORAGE_TENANT_ISOLATION: bool = True
    RAG_TENANT_NAMESPACE_ENABLED: bool = True
    RABBITMQ_TENANT_ROUTING_KEY: bool = True

    # Token checks (gateway still performs signature validation)
    JWT_EXPECTED_ISSUER: Optional[str] = None
    JWT_EXPECTED_AUDIENCE: Optional[str] = None

    @field_validator("LLM_PROVIDER", mode="before")
    @classmethod
    def normalize_llm_provider(cls, value: str) -> str:
        if value == "gemini":
            return "deepseek"
        return value

    @property
    def effective_llm_model(self) -> str:
        if self.LLM_PROVIDER == "deepseek":
            return self.DEEPSEEK_LLM_MODEL
        return self.RAG_LLM_MODEL

    @property
    def effective_llm_base_url(self) -> str:
        if self.LLM_PROVIDER == "deepseek":
            return self.DEEPSEEK_BASE_URL
        return self.effective_self_hosted_llm_base_url

    @property
    def effective_llm_api_key(self) -> str:
        if self.LLM_PROVIDER == "deepseek":
            return self.DEEPSEEK_API_KEY
        return self.effective_self_hosted_llm_api_key

    @property
    def effective_self_hosted_llm_base_url(self) -> str:
        return self.SELF_HOSTED_LLM_BASE_URL or self.VLLM_LLM_BASE_URL

    @property
    def effective_self_hosted_llm_api_key(self) -> str:
        return self.SELF_HOSTED_LLM_API_KEY or self.VLLM_API_KEY

    @property
    def effective_self_hosted_embedding_base_url(self) -> str:
        return self.SELF_HOSTED_EMBEDDING_BASE_URL or self.VLLM_EMBEDDING_BASE_URL

    @property
    def effective_self_hosted_embedding_api_key(self) -> str:
        return self.SELF_HOSTED_EMBEDDING_API_KEY or self.VLLM_API_KEY

    @property
    def effective_embedding_model(self) -> str:
        if self.EMBEDDING_PROVIDER == "voyage":
            return self.VOYAGE_EMBEDDING_MODEL or self.RAG_EMBEDDING_MODEL
        return self.SELF_HOSTED_EMBEDDING_MODEL or self.RAG_EMBEDDING_MODEL

    def validate_llm_provider_config(self) -> list[str]:
        issues: list[str] = []
        if self.LLM_PROVIDER == "self_hosted":
            if not self.effective_self_hosted_llm_base_url:
                issues.append("llm.self_hosted.base_url:not_configured")
            if not self.effective_llm_model:
                issues.append("llm.self_hosted.model:not_configured")
        elif self.LLM_PROVIDER == "deepseek":
            if not self.DEEPSEEK_BASE_URL:
                issues.append("llm.deepseek.base_url:not_configured")
            if not self.DEEPSEEK_API_KEY:
                issues.append("llm.deepseek.api_key:not_configured")
            if not self.effective_llm_model:
                issues.append("llm.deepseek.model:not_configured")
        return issues

    def validate_embedding_provider_config(self) -> list[str]:
        issues: list[str] = []
        if self.EMBEDDING_PROVIDER == "voyage":
            if not self.VOYAGE_API_KEY:
                issues.append("embedding.voyage.api_key:not_configured")
            if not self.effective_embedding_model:
                issues.append("embedding.voyage.model:not_configured")
        elif self.EMBEDDING_PROVIDER == "self_hosted":
            if not self.effective_self_hosted_embedding_base_url:
                issues.append("embedding.self_hosted.base_url:not_configured")
            if not self.effective_embedding_model:
                issues.append("embedding.self_hosted.model:not_configured")
        return issues

    def validate_web_search_provider_config(self, *, enabled: bool = False) -> list[str]:
        issues: list[str] = []
        if not enabled and self.WEB_SEARCH_PROVIDER == "none":
            return issues

        if self.WEB_SEARCH_PROVIDER == "brave":
            if not self.BRAVE_API_KEY:
                issues.append("web_search.brave.api_key:not_configured")
            if not self.BRAVE_SEARCH_BASE_URL:
                issues.append("web_search.brave.base_url:not_configured")
        elif self.WEB_SEARCH_PROVIDER == "duckduckgo":
            if not self.DUCKDUCKGO_BASE_URL:
                issues.append("web_search.duckduckgo.base_url:not_configured")
        return issues

    class Config:
        # Resolve .env relative to this file (app/core/config.py), not CWD
        env_file = str(Path(__file__).resolve().parents[2] / ".env")
        case_sensitive = True
        extra = "ignore"


settings = Settings()
