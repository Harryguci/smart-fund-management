"""Application configuration for NewsCrawlerService."""

from typing import Optional
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    """All configuration loaded from environment variables / .env file."""

    # Application
    APP_NAME: str = "NewsCrawlerService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"

    # Server
    HOST: str = "0.0.0.0"
    PORT: int = 8007

    # ── CafeF crawler settings ───────────────────────────────────────────────
    CAFEF_BASE_URL: str = "https://cafef.vn"
    
    # Category ID mapping: {name: category_id}
    # Pagination: https://cafef.vn/timelinelist/{category_id}/{page}.chn
    CAFEF_CATEGORIES: dict[str, int] = {
        "chung-khoan": 18831,
        "bat-dong-san": 18835,
        "doanh-nghiep": 18836,
        "ngan-hang": 18834,
        "smart-money": 1882020,
        "tai-chinh-quoc-te": 18832,
        "vi-mo": 18833,
        "kinh-te-so": 188127,
        "thi-truong": 18839,
    }

    # ── VNEconomy crawler settings ───────────────────────────────────────────
    VNE_BASE_URL: str = "https://vneconomy.vn"
    
    # Category path mapping: {name: path_segment}
    # Pagination: https://vneconomy.vn/{path}.htm?page={page}
    VNE_CATEGORIES: dict[str, str] = {
        "tai-chinh": "tai-chinh",
        "kinh-doanh": "kinh-doanh",
        "chung-khoan": "chung-khoan",
        "the-gioi": "the-gioi",
        "dau-tu": "dau-tu",
        "bat-dong-san": "bat-dong-san",
        "ngan-hang": "ngan-hang",
        "doanh-nghiep": "doanh-nghiep",
        "vi-mo": "vi-mo",
    }

    # ── Shared crawler settings ──────────────────────────────────────────────
    # Number of listing pages to fetch per crawl cycle (per category)
    CRAWL_MAX_PAGES: int = 3
    # Seconds between crawl cycles (APScheduler interval)
    CRAWL_INTERVAL_SECONDS: int = 300
    # Concurrent article-detail workers (asyncio semaphore)
    CRAWL_WORKERS: int = 4
    # Polite delay (seconds) between individual HTTP requests
    CRAWL_REQUEST_DELAY_SECONDS: float = 1.0
    # HTTP request timeout
    CRAWL_REQUEST_TIMEOUT_SECONDS: int = 15
    # User-Agent header sent with every request
    USER_AGENT: str = "SmartFundCrawler/1.0 (contact: admin@smartfund.vn)"
    # Maximum articles to keep per crawl run (safety cap)
    CRAWL_ARTICLE_LIMIT_PER_RUN: int = 200

    # ── Storage settings ──────────────────────────────────────────────────────
    # Save articles as physical JSON files
    ENABLE_FILE_STORAGE: bool = True
    FILE_STORAGE_PATH: str = "./data/articles"
    # Save raw HTML of article pages for debugging
    SAVE_RAW_HTML: bool = False

    # ── Database ─────────────────────────────────────────────────────────────
    DATABASE_URL: Optional[str] = None
    DATABASE_POOL_SIZE: int = 10
    DATABASE_MAX_OVERFLOW: int = 5

    # ── Redis ─────────────────────────────────────────────────────────────────
    # Used to track already-seen URLs (dedup bloom alternative)
    REDIS_URL: Optional[str] = None

    # ── LLM Settings ──────────────────────────────────────────────────────────
    # Provider: "gemini" | "openai-compatible" | "none"
    LLM_PROVIDER: str = "none"
    LLM_API_KEY: Optional[str] = None
    LLM_BASE_URL: Optional[str] = None  # For openai-compatible
    LLM_MODEL: str = "gemini-1.5-flash"
    LLM_TEMPERATURE: float = 0.0
    LLM_MAX_TOKENS: int = 512

    class Config:
        env_file = ".env"
        case_sensitive = True
        extra = "ignore"


settings = Settings()