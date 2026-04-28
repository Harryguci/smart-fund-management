"""RabbitMQ publisher for RAG events."""

from __future__ import annotations

import json
import logging
from datetime import datetime
from typing import Optional

from app.core.config import settings

logger = logging.getLogger(__name__)


async def publish_rag_query_completed(
    fund_id: str,
    question: str,
    confidence: float,
    source_count: int,
    language: str = "en",
    completed_at: Optional[datetime] = None,
) -> None:
    """
    Publish a rag.query_completed event to RabbitMQ.

    Exchange: SFMS.AIIntelligence (topic).
    Routing key: rag.query_completed.{fundId}
    """
    if not (settings.RABBITMQ_URL and settings.RABBITMQ_URL.strip()):
        logger.debug("RABBITMQ_URL not set; skipping publish_rag_query_completed")
        return

    completed_at = completed_at or datetime.utcnow()
    payload = {
        "event_type": "rag.query_completed",
        "fund_id": fund_id,
        "question": question[:500],
        "confidence": confidence,
        "source_count": source_count,
        "language": language,
        "completed_at": completed_at.isoformat() + "Z",
    }
    body = json.dumps(payload).encode("utf-8")
    routing_key = f"rag.query_completed.{fund_id}"

    try:
        import aio_pika
        from aio_pika import Message

        connection = await aio_pika.connect_robust(settings.RABBITMQ_URL)
        async with connection:
            channel = await connection.channel()
            exchange = await channel.declare_exchange(
                settings.RABBITMQ_EXCHANGE,
                aio_pika.ExchangeType.TOPIC,
                durable=True,
            )
            await exchange.publish(
                Message(body=body, content_type="application/json"),
                routing_key=routing_key,
            )
            logger.info(
                "Published rag.query_completed for fund_id=%s confidence=%.2f",
                fund_id,
                confidence,
            )
    except Exception as e:
        logger.warning(
            "Failed to publish rag.query_completed to RabbitMQ: %s (fund_id=%s)",
            e,
            fund_id,
            exc_info=True,
        )
