"""RabbitMQ publisher for predictive analytics events."""

from __future__ import annotations

import json
import logging
from datetime import datetime
from typing import Optional

from app.core.config import settings

logger = logging.getLogger(__name__)


async def publish_forecast_updated(
    fund_id: str,
    horizon_days: int,
    point_count: int,
    updated_at: Optional[datetime] = None,
) -> None:
    """
    Publish a prediction.forecast_updated event to RabbitMQ.

    Exchange: SFMS.AIIntelligence (topic).
    Routing key: prediction.forecast_updated.{fundId}
    """
    if not (settings.RABBITMQ_URL and settings.RABBITMQ_URL.strip()):
        logger.debug("RABBITMQ_URL not set; skipping publish_forecast_updated")
        return

    updated_at = updated_at or datetime.utcnow()
    payload = {
        "event_type": "prediction.forecast_updated",
        "fund_id": fund_id,
        "horizon_days": horizon_days,
        "point_count": point_count,
        "updated_at": updated_at.isoformat() + "Z",
    }
    body = json.dumps(payload).encode("utf-8")
    routing_key = f"prediction.forecast_updated.{fund_id}"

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
                "Published prediction.forecast_updated for fund_id=%s horizon=%d",
                fund_id,
                horizon_days,
            )
    except Exception as e:
        logger.warning(
            "Failed to publish prediction.forecast_updated to RabbitMQ: %s (fund_id=%s)",
            e,
            fund_id,
            exc_info=True,
        )
