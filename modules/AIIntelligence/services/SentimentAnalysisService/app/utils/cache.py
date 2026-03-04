"""Redis caching utilities for sentiment analysis.

Provides a thin wrapper over redis-py for JSON values and a consistent
key/TTL strategy, using configuration from ``app.core.config.settings``.
"""

from __future__ import annotations

import json
from typing import Any, Optional

import redis

from app.core.config import settings


_redis_client: Optional[redis.Redis] = None


def get_redis_client() -> redis.Redis:
    """Get or create a shared Redis client instance."""
    global _redis_client
    if _redis_client is None:
        _redis_client = redis.Redis.from_url(settings.REDIS_URL)
    return _redis_client


def get_json(key: str) -> Optional[Any]:
    """Retrieve a JSON value from Redis."""
    client = get_redis_client()
    raw = client.get(key)
    if raw is None:
        return None
    try:
        return json.loads(raw)
    except json.JSONDecodeError:
        return None


def set_json(key: str, value: Any, ttl_seconds: Optional[int] = None) -> None:
    """Store a JSON-serializable value in Redis with an optional TTL."""
    client = get_redis_client()
    data = json.dumps(value)
    ttl = ttl_seconds if ttl_seconds is not None else settings.CACHE_TTL
    client.setex(key, ttl, data)


def delete(key: str) -> None:
    """Delete a key from Redis."""
    client = get_redis_client()
    client.delete(key)

