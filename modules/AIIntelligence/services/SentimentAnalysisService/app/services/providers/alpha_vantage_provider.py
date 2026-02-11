"""Alpha Vantage news provider implementation."""

from typing import List, Optional
from datetime import datetime
import httpx
import logging
from app.services.providers.news_provider import NewsProvider
from app.schemas.news import NewsArticle

logger = logging.getLogger(__name__)


class AlphaVantageProvider(NewsProvider):
    """
    Alpha Vantage news data provider.
    
    Uses Alpha Vantage's News Sentiment API to fetch financial news.
    API Docs: https://www.alphavantage.co/documentation/#news-sentiment
    """

    def __init__(self, api_key: str):
        """
        Initialize Alpha Vantage provider.

        Args:
            api_key: Alpha Vantage API key
        """
        self.api_key = api_key
        self.base_url = "https://www.alphavantage.co/query"
        self.client = httpx.AsyncClient(timeout=30.0)

    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """Get news articles for a specific ticker from Alpha Vantage."""
        try:
            params = {
                "function": "NEWS_SENTIMENT",
                "tickers": ticker,
                "apikey": self.api_key,
                "limit": min(limit, 1000),  # Alpha Vantage max limit
            }

            # Add date filters if provided
            if from_date:
                params["time_from"] = from_date.strftime("%Y%m%dT%H%M")
            if to_date:
                params["time_to"] = to_date.strftime("%Y%m%dT%H%M")

            response = await self.client.get(self.base_url, params=params)
            response.raise_for_status()
            data = response.json()

            # Parse Alpha Vantage response
            articles = []
            for item in data.get("feed", [])[:limit]:
                article = self._parse_article(item, ticker)
                if article:
                    articles.append(article)

            logger.info(
                f"Fetched {len(articles)} articles for {ticker} from Alpha Vantage"
            )
            return articles

        except Exception as e:
            logger.error(f"Error fetching news from Alpha Vantage: {e}")
            return []

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """Get general financial news from Alpha Vantage."""
        try:
            params = {
                "function": "NEWS_SENTIMENT",
                "apikey": self.api_key,
                "limit": min(limit, 1000),
            }

            if keywords:
                params["topics"] = ",".join(keywords)

            if from_date:
                params["time_from"] = from_date.strftime("%Y%m%dT%H%M")
            if to_date:
                params["time_to"] = to_date.strftime("%Y%m%dT%H%M")

            response = await self.client.get(self.base_url, params=params)
            response.raise_for_status()
            data = response.json()

            articles = []
            for item in data.get("feed", [])[:limit]:
                article = self._parse_article(item)
                if article:
                    articles.append(article)

            logger.info(f"Fetched {len(articles)} general articles from Alpha Vantage")
            return articles

        except Exception as e:
            logger.error(f"Error fetching general news from Alpha Vantage: {e}")
            return []

    def _parse_article(
        self, item: dict, ticker: Optional[str] = None
    ) -> Optional[NewsArticle]:
        """Parse Alpha Vantage article format to NewsArticle schema."""
        try:
            # Extract ticker sentiment if available
            relevance_score = None
            if ticker and "ticker_sentiment" in item:
                for ts in item["ticker_sentiment"]:
                    if ts.get("ticker") == ticker:
                        relevance_score = float(ts.get("relevance_score", 0))
                        break

            return NewsArticle(
                title=item.get("title", ""),
                url=item.get("url", ""),
                content=item.get("summary", ""),
                summary=item.get("summary", "")[:200] + "..."
                if len(item.get("summary", "")) > 200
                else item.get("summary", ""),
                source=item.get("source", "Alpha Vantage"),
                author=item.get("authors", [None])[0] if item.get("authors") else None,
                published_at=datetime.strptime(
                    item.get("time_published", ""), "%Y%m%dT%H%M%S"
                ),
                ticker=ticker,
                relevance_score=relevance_score,
                language="en",
            )
        except Exception as e:
            logger.warning(f"Failed to parse article: {e}")
            return None

    def get_provider_name(self) -> str:
        """Get provider name."""
        return "AlphaVantage"

    async def health_check(self) -> bool:
        """Check if Alpha Vantage API is accessible."""
        try:
            params = {"function": "NEWS_SENTIMENT", "apikey": self.api_key, "limit": 1}
            response = await self.client.get(self.base_url, params=params)
            return response.status_code == 200
        except Exception as e:
            logger.error(f"Alpha Vantage health check failed: {e}")
            return False

    async def close(self):
        """Close HTTP client."""
        await self.client.aclose()
