"""Redis caching utilities for sentiment analysis.

Provides a thin wrapper over redis-py for JSON values and a consistent
key/TTL strategy, using configuration from ``app.core.config.settings``.

If REDIS_URL is not configured, all cache operations are no-ops so the
service can run without Redis in development.
"""

from __future__ import annotations

import json
import logging
from typing import Any, Optional

import redis

from app.core.config import settings

logger = logging.getLogger(__name__)

_redis_client: Optional[redis.Redis] = None


def get_redis_client() -> Optional[redis.Redis]:
    """Get or create a shared Redis client instance.
    
    Returns None if REDIS_URL is not configured.
    """
    global _redis_client
    if _redis_client is None:
        if not settings.REDIS_URL:
            return None
        try:
            _redis_client = redis.Redis.from_url(settings.REDIS_URL)
        except Exception as e:
            logger.warning("Failed to connect to Redis: %s. Caching disabled.", e)
            return None
    return _redis_client


def get_json(key: str) -> Optional[Any]:
    """Retrieve a JSON value from Redis. Returns None if Redis is unavailable."""
    client = get_redis_client()
    if client is None:
        return None
    try:
        raw = client.get(key)
        if raw is None:
            return None
        return json.loads(raw)
    except Exception:
        return None


def set_json(key: str, value: Any, ttl_seconds: Optional[int] = None) -> None:
    """Store a JSON-serializable value in Redis with an optional TTL. No-op if Redis is unavailable."""
    client = get_redis_client()
    if client is None:
        return
    try:
        data = json.dumps(value)
        ttl = ttl_seconds if ttl_seconds is not None else settings.CACHE_TTL
        client.setex(key, ttl, data)
    except Exception:
        pass


def delete(key: str) -> None:
    """Delete a key from Redis. No-op if Redis is unavailable."""
    client = get_redis_client()
    if client is None:
        return
    try:
        client.delete(key)
    except Exception:
        pass

