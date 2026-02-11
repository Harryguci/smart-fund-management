"""Abstract base class for news data providers."""

from abc import ABC, abstractmethod
from typing import List, Optional
from datetime import datetime
from app.schemas.news import NewsArticle


class NewsProvider(ABC):
    """
    Abstract base class for news data providers.
    
    This enables the Provider pattern, allowing easy switching between
    different news sources (Alpha Vantage, NewsAPI, custom crawler, etc.)
    """

    @abstractmethod
    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """
        Get news articles related to a specific ticker.

        Args:
            ticker: Stock ticker symbol (e.g., "AAPL")
            limit: Maximum number of articles to return
            from_date: Start date for news articles
            to_date: End date for news articles

        Returns:
            List of NewsArticle objects
        """
        pass

    @abstractmethod
    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """
        Get general financial news articles.

        Args:
            keywords: Optional keywords to filter news
            limit: Maximum number of articles to return
            from_date: Start date for news articles
            to_date: End date for news articles

        Returns:
            List of NewsArticle objects
        """
        pass

    @abstractmethod
    def get_provider_name(self) -> str:
        """
        Get the name of this provider.

        Returns:
            Provider name (e.g., "AlphaVantage", "NewsAPI", "CustomCrawler")
        """
        pass

    @abstractmethod
    async def health_check(self) -> bool:
        """
        Check if the provider is accessible and API keys are valid.

        Returns:
            True if provider is healthy, False otherwise
        """
        pass
