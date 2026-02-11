"""NewsAPI provider implementation."""

from typing import List, Optional
from datetime import datetime
import httpx
import logging
from app.services.providers.news_provider import NewsProvider
from app.schemas.news import NewsArticle

logger = logging.getLogger(__name__)


class NewsAPIProvider(NewsProvider):
    """
    NewsAPI data provider.
    
    Uses NewsAPI to fetch financial news articles.
    API Docs: https://newsapi.org/docs
    """

    def __init__(self, api_key: str):
        """
        Initialize NewsAPI provider.

        Args:
            api_key: NewsAPI key
        """
        self.api_key = api_key
        self.base_url = "https://newsapi.org/v2/everything"
        self.client = httpx.AsyncClient(timeout=30.0)

    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """Get news articles for a specific ticker from NewsAPI."""
        try:
            # Build query for ticker
            query = f"{ticker} stock OR {ticker} earnings OR {ticker} financial"

            params = {
                "q": query,
                "apiKey": self.api_key,
                "pageSize": min(limit, 100),  # NewsAPI max
                "language": "en",
                "sortBy": "publishedAt",
            }

            if from_date:
                params["from"] = from_date.isoformat()
            if to_date:
                params["to"] = to_date.isoformat()

            response = await self.client.get(self.base_url, params=params)
            response.raise_for_status()
            data = response.json()

            articles = []
            for item in data.get("articles", [])[:limit]:
                article = self._parse_article(item, ticker)
                if article:
                    articles.append(article)

            logger.info(f"Fetched {len(articles)} articles for {ticker} from NewsAPI")
            return articles

        except Exception as e:
            logger.error(f"Error fetching news from NewsAPI: {e}")
            return []

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        """Get general financial news from NewsAPI."""
        try:
            # Default to financial news if no keywords
            query = " OR ".join(keywords) if keywords else "stock market OR finance"

            params = {
                "q": query,
                "apiKey": self.api_key,
                "pageSize": min(limit, 100),
                "language": "en",
                "sortBy": "publishedAt",
            }

            if from_date:
                params["from"] = from_date.isoformat()
            if to_date:
                params["to"] = to_date.isoformat()

            response = await self.client.get(self.base_url, params=params)
            response.raise_for_status()
            data = response.json()

            articles = []
            for item in data.get("articles", [])[:limit]:
                article = self._parse_article(item)
                if article:
                    articles.append(article)

            logger.info(f"Fetched {len(articles)} general articles from NewsAPI")
            return articles

        except Exception as e:
            logger.error(f"Error fetching general news from NewsAPI: {e}")
            return []

    def _parse_article(
        self, item: dict, ticker: Optional[str] = None
    ) -> Optional[NewsArticle]:
        """Parse NewsAPI article format to NewsArticle schema."""
        try:
            return NewsArticle(
                title=item.get("title", ""),
                url=item.get("url", ""),
                content=item.get("content", ""),
                summary=item.get("description", ""),
                source=item.get("source", {}).get("name", "NewsAPI"),
                author=item.get("author"),
                published_at=datetime.fromisoformat(
                    item.get("publishedAt", "").replace("Z", "+00:00")
                ),
                ticker=ticker,
                relevance_score=None,  # NewsAPI doesn't provide relevance scores
                language="en",
            )
        except Exception as e:
            logger.warning(f"Failed to parse article: {e}")
            return None

    def get_provider_name(self) -> str:
        """Get provider name."""
        return "NewsAPI"

    async def health_check(self) -> bool:
        """Check if NewsAPI is accessible."""
        try:
            params = {"q": "test", "apiKey": self.api_key, "pageSize": 1}
            response = await self.client.get(self.base_url, params=params)
            return response.status_code == 200
        except Exception as e:
            logger.error(f"NewsAPI health check failed: {e}")
            return False

    async def close(self):
        """Close HTTP client."""
        await self.client.aclose()
