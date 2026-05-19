"""RabbitMQ publisher for AI recommendation batch events."""

from __future__ import annotations

import json
import logging
from datetime import datetime, timezone
from typing import Optional

from app.core.config import settings

logger = logging.getLogger(__name__)


async def publish_recommendation_run_completed(
    run_id: str,
    symbol_count: int,
    trigger_type: str = "manual",
    tenant_id: Optional[str] = None,
) -> None:
    """Publish ai.recommendations.run.completed to RabbitMQ."""
    if not (settings.RABBITMQ_URL and settings.RABBITMQ_URL.strip()):
        logger.debug("RABBITMQ_URL not set; skipping publish_recommendation_run_completed")
        return

    completed_at = datetime.now(timezone.utc)
    payload = {
        "event_type": "ai.recommendations.run.completed",
        "run_id": run_id,
        "tenant_id": tenant_id,
        "symbol_count": symbol_count,
        "trigger_type": trigger_type,
        "completed_at": completed_at.isoformat().replace("+00:00", "Z"),
    }
    body = json.dumps(payload).encode("utf-8")
    routing_key = "ai.recommendations.run.completed"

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
                "Published ai.recommendations.run.completed run_id=%s symbols=%s",
                run_id,
                symbol_count,
            )
    except Exception as exc:
        logger.warning(
            "Failed to publish recommendation run completed to RabbitMQ: %s (run_id=%s)",
            exc,
            run_id,
            exc_info=True,
        )
