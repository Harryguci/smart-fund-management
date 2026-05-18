"""Provider factory for creating news providers."""

from typing import Optional
from enum import Enum
import logging
from app.core.config import settings
from app.services.providers.news_provider import NewsProvider
from app.services.providers.alpha_vantage_provider import AlphaVantageProvider
from app.services.providers.newsapi_provider import NewsAPIProvider
from app.services.providers.custom_crawler_provider import CustomCrawlerProvider
from app.services.providers.provider_system_provider import ProviderSystemNewsProvider
from app.services.providers.cafef_provider import CafeFProvider
from app.services.providers.etl_news_db_provider import EtlNewsDbProvider

logger = logging.getLogger(__name__)


class ProviderType(str, Enum):
    """Available news provider types."""

    ETL_DB = "etl_db"
    CAFEF = "cafef"            # Vietnamese financial news via NewsCrawlerService
    PROVIDER_SYSTEM = "provider_system"
    ALPHA_VANTAGE = "alpha_vantage"
    NEWSAPI = "newsapi"
    CUSTOM_CRAWLER = "custom_crawler"


class NewsProviderFactory:
    """
    Factory for creating news provider instances.
    
    This implements the Factory pattern to easily create and switch
    between different news data providers.
    
    Usage:
        provider = NewsProviderFactory.create_provider(ProviderType.ALPHA_VANTAGE)
        articles = await provider.get_news_by_ticker("AAPL")
    """

    @staticmethod
    def create_provider(
        provider_type: ProviderType = ProviderType.ALPHA_VANTAGE,
        api_key: Optional[str] = None,
    ) -> NewsProvider:
        """
        Create a news provider instance.

        Args:
            provider_type: Type of provider to create
            api_key: API key for the provider (if required)

        Returns:
            NewsProvider instance

        Raises:
            ValueError: If provider type is invalid or API key is missing
        """
        if provider_type == ProviderType.ETL_DB:
            logger.info("Creating ETL/news DB provider")
            return EtlNewsDbProvider()

        elif provider_type == ProviderType.CAFEF:
            base_url = settings.CAFEF_CRAWLER_BASE_URL
            if not base_url:
                raise ValueError(
                    "CAFEF_CRAWLER_BASE_URL not configured. "
                    "Set it in .env (e.g. http://localhost:8007)"
                )
            logger.info("Creating CafeF provider (url=%s)", base_url)
            return CafeFProvider(
                base_url=base_url,
                timeout_seconds=settings.CAFEF_CRAWLER_TIMEOUT_SECONDS,
            )

        elif provider_type == ProviderType.PROVIDER_SYSTEM:
            if not settings.PROVIDER_SYSTEM_BASE_URL:
                raise ValueError(
                    "ProviderSystem base URL not configured. Set PROVIDER_SYSTEM_BASE_URL in .env"
                )
            key = api_key or settings.PROVIDER_SYSTEM_API_KEY
            if not key:
                raise ValueError(
                    "ProviderSystem API key not configured. Set PROVIDER_SYSTEM_API_KEY in .env"
                )
            logger.info("Creating ProviderSystem provider")
            return ProviderSystemNewsProvider(
                base_url=settings.PROVIDER_SYSTEM_BASE_URL,
                api_key=key,
                timeout_seconds=settings.PROVIDER_SYSTEM_TIMEOUT_SECONDS,
                rate_limit_rpm=settings.PROVIDER_SYSTEM_RATE_LIMIT_RPM,
                max_symbols_per_request=settings.PROVIDER_SYSTEM_MAX_SYMBOLS_PER_REQUEST,
                api_key_header_name=settings.PROVIDER_SYSTEM_API_KEY_HEADER_NAME,
                ticker_path=settings.PROVIDER_SYSTEM_TICKER_PATH,
                batch_path=settings.PROVIDER_SYSTEM_BATCH_PATH,
                search_path=settings.PROVIDER_SYSTEM_SEARCH_PATH,
                mode=settings.PROVIDER_SYSTEM_NEWS_MODE,
            )

        elif provider_type == ProviderType.ALPHA_VANTAGE:
            key = api_key or settings.ALPHA_VANTAGE_API_KEY
            if not key or key == "your_key_here":
                raise ValueError(
                    "Alpha Vantage API key not configured. "
                    "Set ALPHA_VANTAGE_API_KEY in .env"
                )
            logger.info("Creating Alpha Vantage provider")
            return AlphaVantageProvider(api_key=key)

        elif provider_type == ProviderType.NEWSAPI:
            key = api_key or settings.NEWSAPI_KEY
            if not key or key == "your_key_here":
                raise ValueError(
                    "NewsAPI key not configured. Set NEWSAPI_KEY in .env"
                )
            logger.info("Creating NewsAPI provider")
            return NewsAPIProvider(api_key=key)

        elif provider_type == ProviderType.CUSTOM_CRAWLER:
            logger.info("Creating Custom Crawler provider")
            return CustomCrawlerProvider()

        else:
            raise ValueError(f"Unknown provider type: {provider_type}")

    @staticmethod
    def get_default_provider() -> NewsProvider:
        """
        Get the default news provider based on configuration.

        Returns:
            Default NewsProvider instance
        """
        # Prefer the in-stack ETL/news database first.
        try:
            return NewsProviderFactory.create_provider(ProviderType.ETL_DB)
        except ValueError:
            pass

        # Try CafeF (Vietnamese news crawler) first — highest priority
        try:
            return NewsProviderFactory.create_provider(ProviderType.CAFEF)
        except ValueError:
            pass

        # Try ProviderSystem next
        try:
            return NewsProviderFactory.create_provider(ProviderType.PROVIDER_SYSTEM)
        except ValueError:
            pass

        # Try Alpha Vantage next
        try:
            return NewsProviderFactory.create_provider(ProviderType.ALPHA_VANTAGE)
        except ValueError:
            pass

        # Fallback to NewsAPI
        try:
            return NewsProviderFactory.create_provider(ProviderType.NEWSAPI)
        except ValueError:
            pass

        # Final fallback to custom crawler
        logger.warning(
            "No API keys configured, falling back to Custom Crawler provider"
        )
        return NewsProviderFactory.create_provider(ProviderType.CUSTOM_CRAWLER)


# Global provider instance (can be changed at runtime)
_default_provider: Optional[NewsProvider] = None


def get_news_provider() -> NewsProvider:
    """
    Get or create the default news provider (singleton pattern).

    Returns:
        NewsProvider instance
    """
    global _default_provider
    if _default_provider is None:
        _default_provider = NewsProviderFactory.get_default_provider()
    return _default_provider


def set_news_provider(provider: NewsProvider):
    """
    Set a custom news provider.

    This allows runtime switching of providers.

    Args:
        provider: NewsProvider instance to use
    """
    global _default_provider
    _default_provider = provider
    logger.info(f"News provider set to: {provider.get_provider_name()}")
