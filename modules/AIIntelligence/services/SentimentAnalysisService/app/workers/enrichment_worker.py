import asyncio
import json
import logging
import aio_pika
from datetime import datetime
from sqlalchemy import select
from app.core.config import settings
from app.db.session import NewsCrawlerSessionLocal, FeatureStoreSessionLocal
from app.db.repositories.feature_store_repository import FeatureStoreRepository
from app.services.sentiment_service import SentimentService
from app.ml.finbert_model import get_model
from app.models.ticker_feature import TickerFeature

logger = logging.getLogger(__name__)

class EnrichmentWorker:
    def __init__(self):
        self.sentiment_service = SentimentService(finbert_model=get_model())

    async def start(self):
        """Start the RabbitMQ consumer."""
        connection = await aio_pika.connect_robust(settings.RABBITMQ_URL)
        channel = await connection.channel()
        
        # Declare exchange and queue
        exchange = await channel.declare_exchange(
            settings.RABBITMQ_EXCHANGE, aio_pika.ExchangeType.TOPIC, durable=True
        )
        queue = await channel.declare_queue(settings.RABBITMQ_ENRICHMENT_QUEUE, durable=True)
        await queue.bind(exchange, routing_key="news.enriched.request")

        logger.info(f"Worker started. Listening on queue: {settings.RABBITMQ_ENRICHMENT_QUEUE}")

        async with queue.iterator() as queue_iter:
            async for message in queue_iter:
                async with message.process():
                    try:
                        payload = json.loads(message.body.decode())
                        await self.process_request(payload)
                    except Exception as e:
                        logger.error(f"Error processing enrichment message: {e}", exc_info=True)

    async def process_request(self, payload: dict):
        """
        Process a single enrichment request.
        Payload expected: { "ticker": "AAPL", "date": "2024-05-01", "article_ids": [...] }
        """
        ticker = payload.get("ticker")
        feature_date_str = payload.get("date")
        article_ids = payload.get("article_ids", [])

        if not ticker or not feature_date_str:
            logger.warning("Invalid payload received in enrichment worker")
            return

        feature_date = datetime.strptime(feature_date_str, "%Y-%m-%d").date()
        logger.info(f"Processing enrichment for {ticker} on {feature_date}...")

        # 1. Fetch articles from NewsCrawler DB
        # Note: We need a dynamic query since we don't have the full model in this service
        # But we can use raw SQL or just assume the articles exist in the database we have access to
        
        # Calculate sentiment
        sentiment_score = await self._calculate_aggregated_sentiment(ticker, article_ids)
        
        if sentiment_score is not None:
            # 2. Update Feature Store
            async with FeatureStoreSessionLocal() as session:
                repo = FeatureStoreRepository(session)
                await repo.update_sentiment_score(ticker, feature_date, sentiment_score)

    async def _calculate_aggregated_sentiment(self, ticker: str, article_ids: list) -> float:
        """Fetch articles and calculate average sentiment score."""
        # For this prototype, we'll fetch the content of articles from the SmartFund_News DB
        from sqlalchemy import text
        
        async with NewsCrawlerSessionLocal() as session:
            # We use text() to avoid needing the full model definition if it's complex
            query = text("SELECT title, summary, content FROM crawled_articles WHERE id = ANY(:ids)")
            result = await session.execute(query, {"ids": article_ids})
            articles = result.fetchall()

        if not articles:
            logger.warning(f"No articles found in NewsCrawler DB for IDs: {article_ids}")
            return 0.0

        scores = []
        for article in articles:
            text_to_analyze = f"{article.title}. {article.summary or ''}"
            if not text_to_analyze.strip():
                continue
                
            sentiment = await self.sentiment_service.analyze_text(text_to_analyze)
            # score = bullish - bearish (simple formula for -1 to 1 range)
            scores.append(sentiment.bullish_score - sentiment.bearish_score)

        if not scores:
            return 0.0
            
        return sum(scores) / len(scores)

async def run_worker():
    worker = EnrichmentWorker()
    await worker.start()

if __name__ == "__main__":
    logging.basicConfig(level=logging.INFO)
    asyncio.run(run_worker())
