import logging
import redis.asyncio as redis
from app.core.config import settings

logger = logging.getLogger(__name__)

class RedisClient:
    def __init__(self):
        self.redis_url = settings.REDIS_URL
        self._redis = None

    async def connect(self):
        if not self._redis:
            try:
                self._redis = await redis.from_url(
                    self.redis_url, 
                    encoding="utf-8", 
                    decode_responses=True
                )
                logger.info("Connected to Redis at %s", self.redis_url)
            except Exception as e:
                logger.error("Failed to connect to Redis: %s", e)
                self._redis = None

    async def disconnect(self):
        if self._redis:
            await self._redis.close()
            logger.info("Disconnected from Redis")

    async def get(self, key: str):
        if not self._redis:
            await self.connect()
        if self._redis:
            return await self._redis.get(key)
        return None

    async def set(self, key: str, value: str, expire: int = None):
        if not self._redis:
            await self.connect()
        if self._redis:
            await self._redis.set(key, value, ex=expire)

    async def ping(self) -> bool:
        """Check if Redis is reachable."""
        if not self._redis:
            await self.connect()
        if self._redis:
            try:
                return await self._redis.ping()
            except Exception as e:
                logger.error("Redis ping failed: %s", e)
                return False
        return False

redis_client = RedisClient()
