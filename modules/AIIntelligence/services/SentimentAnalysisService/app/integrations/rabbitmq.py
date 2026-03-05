"""RabbitMQ publisher for AI sentiment events."""

from __future__ import annotations

import json
import logging
from datetime import datetime
from typing import Optional

from app.core.config import settings

logger = logging.getLogger(__name__)


async def publish_sentiment_shift(
    ticker: str,
    shift_type: str,
    magnitude: float,
    current_sentiment: str,
    previous_sentiment: str,
    severity: str,
    detected_at: Optional[datetime] = None,
) -> None:
    """
    Publish a sentiment.shift_detected event to RabbitMQ.

    Exchange: SFMS.AIIntelligence (topic).
    Routing key: sentiment.shift_detected.{ticker}

    No-ops if RABBITMQ_URL is not set. Logs and returns on connection/publish errors.
    """
    if not (settings.RABBITMQ_URL and settings.RABBITMQ_URL.strip()):
        logger.debug("RABBITMQ_URL not set; skipping publish_sentiment_shift")
        return

    detected_at = detected_at or datetime.utcnow()
    payload = {
        "event_type": "sentiment.shift_detected",
        "ticker": ticker,
        "shift_type": shift_type,
        "magnitude": magnitude,
        "current_sentiment": current_sentiment,
        "previous_sentiment": previous_sentiment,
        "severity": severity,
        "detected_at": detected_at.isoformat() + "Z",
    }
    body = json.dumps(payload).encode("utf-8")
    routing_key = f"sentiment.shift_detected.{ticker}"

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
                "Published sentiment.shift_detected for ticker=%s severity=%s",
                ticker,
                severity,
            )
    except Exception as e:
        logger.warning(
            "Failed to publish sentiment shift to RabbitMQ: %s (ticker=%s)",
            e,
            ticker,
            exc_info=True,
        )
