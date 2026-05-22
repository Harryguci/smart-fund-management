"""Core sentiment analysis service."""

import logging
from datetime import datetime, timedelta
from typing import Any, Iterable, List, Optional

from app.core.config import settings
from app.schemas.news import NewsArticle
from app.schemas.sentiment import (
    SentimentScore,
    TickerHistoryPoint,
    TickerSentimentHistoryResponse,
    TickerSentimentResult,
)
from app.services.providers.news_provider import NewsProvider
from app.services.providers.provider_factory import get_news_provider
from app.utils import cache as cache_utils
from app.db.repositories.feature_store_repository import FeatureStoreRepository
from app.db.session import FeatureStoreSessionLocal
from app.models.ticker_feature import TickerFeature
from sqlalchemy import select, desc

logger = logging.getLogger(__name__)


class SentimentService:
    """Core service for sentiment analysis operations."""

    def __init__(self, finbert_model: Any, news_provider: Optional[NewsProvider] = None):
        """
        Initialize sentiment service.

        Args:
            finbert_model: FinBERT model instance
        """
        self.model = finbert_model
        # Allow injecting a specific provider (useful for tests); otherwise use default factory
        self.news_provider = news_provider or get_news_provider()

    async def analyze_text(self, text: str) -> SentimentScore:
        """
        Analyze sentiment of arbitrary text.

        Args:
            text: Text to analyze

        Returns:
            SentimentScore with classification

        Raises:
            ValueError: If text is empty
        """
        if not text or len(text.strip()) == 0:
            raise ValueError("Text cannot be empty")

        logger.info(f"Analyzing text sentiment (length: {len(text)} chars)")

        scores = self.model.predict(text)
        return self._build_sentiment_score(scores)

    async def analyze_batch_text(self, texts: Iterable[str]) -> List[SentimentScore]:
        """
        Analyze sentiment for a batch of texts.

        Texts are processed sequentially for now; this can be optimized later
        with true model batching once performance requirements demand it.
        """
        results: List[SentimentScore] = []
        for text in texts:
            if not text or not text.strip():
                raise ValueError("Texts in batch cannot be empty")
            scores = self.model.predict(text)
            results.append(self._build_sentiment_score(scores))
        return results

    async def analyze_ticker(
        self,
        ticker: str,
        lookback_hours: int = 24,
        limit: int = 50,
        provider: Optional[NewsProvider] = None,
    ) -> TickerSentimentResult:
        """
        Analyze aggregated sentiment for a given ticker using recent news.

        Args:
            ticker: Stock ticker symbol (e.g., "AAPL").
            lookback_hours: How many past hours of news to consider.
            limit: Maximum number of articles to analyze.
            provider: Optional explicit NewsProvider; falls back to default.

        Raises:
            ValueError: If ticker is empty or no articles are found.
        """
        if not ticker or not ticker.strip():
            raise ValueError("Ticker cannot be empty")

        normalized_ticker = ticker.upper()

        # 1. Check Feature Store first (pre-calculated via ETL market/news pipelines)
        db_result = await self.get_ticker_sentiment_from_feature_store(normalized_ticker)
        if db_result and db_result.get("article_count", 0) > 0:
            logger.info("Feature Store hit for ticker %s", normalized_ticker)
            return TickerSentimentResult(**db_result)

        # 2. Check local cache
        cache_key = f"sentiment:ticker:{normalized_ticker}:{lookback_hours}"
        cached = cache_utils.get_json(cache_key)
        if cached:
            logger.info("Cache hit for ticker %s (window=%sh)", normalized_ticker, lookback_hours)
            return TickerSentimentResult(**cached, cache_hit=True)

        provider_to_use = provider or self.news_provider

        to_ts = datetime.utcnow()
        from_ts = to_ts - timedelta(hours=lookback_hours)

        logger.info(
            "Fetching news for ticker %s from %s to %s (limit=%s, provider=%s)",
            normalized_ticker,
            from_ts.isoformat(),
            to_ts.isoformat(),
            limit,
            provider_to_use.get_provider_name(),
        )

        articles: List[NewsArticle] = await provider_to_use.get_news_by_ticker(
            ticker=normalized_ticker,
            limit=limit,
            from_date=from_ts,
            to_date=to_ts,
        )

        if not articles:
            logger.warning("No news articles found for ticker %s — returning neutral placeholder", normalized_ticker)
            return TickerSentimentResult(
                sentiment="neutral",
                confidence=0.0,
                bullish_score=0.0,
                bearish_score=0.0,
                neutral_score=1.0,
                ticker=normalized_ticker,
                topic=normalized_ticker,
                article_count=0,
                from_timestamp=from_ts,
                to_timestamp=to_ts,
                provider_used=provider_to_use.get_provider_name(),
                cache_hit=False,
            )

        # Run sentiment on each article (use summary/content to keep it short)
        bullish_sum = bearish_sum = neutral_sum = 0.0
        analyzed_count = 0

        for article in articles:
            text_parts = [article.title]
            if article.summary:
                text_parts.append(article.summary)
            elif article.content:
                text_parts.append(article.content)
            text = ". ".join(part for part in text_parts if part)

            if not text:
                continue

            # Optional per-article cache to avoid re-analyzing the same URL
            article_key = None
            if article.url:
                article_key = f"sentiment:article:{hash(article.url)}"
                cached_article = cache_utils.get_json(article_key)
                if cached_article:
                    scores = cached_article
                else:
                    scores = self.model.predict(text)
                    cache_utils.set_json(
                        article_key,
                        scores,
                        ttl_seconds=24 * 60 * 60,
                    )
            else:
                scores = self.model.predict(text)
            bullish_sum += scores["bullish"]
            bearish_sum += scores["bearish"]
            neutral_sum += scores["neutral"]
            analyzed_count += 1

        if analyzed_count == 0:
            raise ValueError(f"No analyzable news content found for ticker {ticker}")

        # Aggregate by averaging probabilities across articles
        bullish_avg = bullish_sum / analyzed_count
        bearish_avg = bearish_sum / analyzed_count
        neutral_avg = neutral_sum / analyzed_count

        aggregate_scores = {
            "bullish": bullish_avg,
            "bearish": bearish_avg,
            "neutral": neutral_avg,
        }

        base_score = self._build_sentiment_score(aggregate_scores)

        result = TickerSentimentResult(
            sentiment=base_score.sentiment,
            confidence=base_score.confidence,
            bullish_score=base_score.bullish_score,
            bearish_score=base_score.bearish_score,
            neutral_score=base_score.neutral_score,
            ticker=normalized_ticker,
            topic=normalized_ticker,
            article_count=analyzed_count,
            from_timestamp=from_ts,
            to_timestamp=to_ts,
            provider_used=provider_to_use.get_provider_name(),
            cache_hit=False,
        )

        # Store in ticker-level cache
        cache_utils.set_json(
            cache_key,
            result.model_dump(),
            ttl_seconds=settings.CACHE_TTL,
        )

        return result

    async def get_ticker_sentiment_from_feature_store(self, ticker: str) -> Optional[dict]:
        """Fetch the latest pre-calculated sentiment from the Feature Store."""
        async with FeatureStoreSessionLocal() as session:
            stmt = select(TickerFeature).where(
                TickerFeature.ticker == ticker.upper()
            ).order_by(desc(TickerFeature.date)).limit(1)
            
            result = await session.execute(stmt)
            feature = result.scalar_one_or_none()
            
            if feature and feature.sentiment_score is not None:
                # Map Feature Store score back to TickerSentimentResult structure
                # Note: This is an approximation since Feature Store stores a single float
                sentiment = "neutral"
                if feature.sentiment_score > 0.2: sentiment = "bullish"
                elif feature.sentiment_score < -0.2: sentiment = "bearish"
                
                return {
                    "sentiment": sentiment,
                    "confidence": min(1.0, abs(feature.sentiment_score)),
                    "bullish_score": min(1.0, max(0.0, feature.sentiment_score)),
                    "bearish_score": min(1.0, max(0.0, -feature.sentiment_score)),
                    "neutral_score": max(0.0, 1.0 - min(1.0, abs(feature.sentiment_score))),
                    "ticker": ticker.upper(),
                    "topic": ticker.upper(),
                    "article_count": 0,
                    "from_timestamp": datetime.combine(feature.date, datetime.min.time()),
                    "to_timestamp": datetime.combine(feature.date, datetime.max.time()),
                    "provider_used": "feature_store",
                    "cache_hit": True
                }
        return None

    async def get_news_with_sentiment(
        self,
        ticker: str,
        limit: int = 50,
        provider: Optional[NewsProvider] = None,
    ) -> List[dict]:
        """
        Fetch news for a ticker and analyze sentiment for each article.
        Returns a list of article dictionaries with 'sentiment' and 'sentiment_score' added.
        """
        normalized_ticker = ticker.upper()
        provider_to_use = provider or self.news_provider

        # Fetch news
        articles = await provider_to_use.get_news_by_ticker(
            ticker=normalized_ticker,
            limit=limit
        )

        results = []
        for article in articles:
            text_parts = [article.title]
            if article.summary:
                text_parts.append(article.summary)
            elif article.content:
                text_parts.append(article.content)
            text = ". ".join(part for part in text_parts if part)

            sentiment_data = {"sentiment": "neutral", "confidence": 0.0}
            if text:
                score = await self.analyze_text(text)
                sentiment_data = {
                    "sentiment": score.sentiment,
                    "confidence": score.confidence,
                    "bullish_score": score.bullish_score,
                    "bearish_score": score.bearish_score,
                    "neutral_score": score.neutral_score
                }

            results.append({
                "title": article.title,
                "url": article.url,
                "summary": article.summary,
                "source": article.source,
                "published_at": article.published_at.isoformat() if article.published_at else None,
                "tickers": [article.ticker] if article.ticker else [],
                "topic": article.topic,
                **sentiment_data
            })

        return results

    async def get_ticker_history(
        self,
        ticker: str,
        points: List[TickerHistoryPoint],
    ) -> TickerSentimentHistoryResponse:
        """
        Build ticker history response from pre-fetched history points.

        This keeps the service layer independent from the actual persistence layer
        (repository is expected to prepare the list of points).
        """
        return TickerSentimentHistoryResponse(ticker=ticker.upper(), points=points)

    @staticmethod
    def _build_sentiment_score(scores: dict) -> SentimentScore:
        """Build a SentimentScore object from raw score dictionary."""
        sentiment = max(scores, key=scores.get)
        confidence = scores[sentiment]

        logger.info(
            "Sentiment analysis complete: %s (confidence: %.2f)",
            sentiment,
            confidence,
        )

        return SentimentScore(
            sentiment=sentiment,
            confidence=confidence,
            bullish_score=float(scores["bullish"]),
            bearish_score=float(scores["bearish"]),
            neutral_score=float(scores["neutral"]),
        )

