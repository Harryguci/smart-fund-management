"""Async rate limiter backed by asyncio.Semaphore + per-request delay."""

from __future__ import annotations

import asyncio
import logging
from contextlib import asynccontextmanager
from typing import AsyncIterator

logger = logging.getLogger(__name__)


class AsyncRateLimiter:
    """
    Simple async rate limiter combining:
    - A Semaphore to cap *concurrent* in-flight requests
    - A fixed delay between acquiring the semaphore (polite crawling)

    Usage::

        limiter = AsyncRateLimiter(max_concurrent=4, delay_seconds=1.0)

        async with limiter.throttle():
            response = await http_client.get(url)
    """

    def __init__(self, max_concurrent: int = 4, delay_seconds: float = 1.0) -> None:
        self._semaphore = asyncio.Semaphore(max_concurrent)
        self._delay = delay_seconds
        self._lock = asyncio.Lock()
        self._last_request_time: float = 0.0

    @asynccontextmanager
    async def throttle(self) -> AsyncIterator[None]:
        """Context manager that enforces concurrency cap + per-request delay."""
        async with self._semaphore:
            async with self._lock:
                now = asyncio.get_event_loop().time()
                elapsed = now - self._last_request_time
                wait = self._delay - elapsed
                if wait > 0:
                    logger.debug("Rate limiter sleeping %.2fs", wait)
                    await asyncio.sleep(wait)
                self._last_request_time = asyncio.get_event_loop().time()
            yield
