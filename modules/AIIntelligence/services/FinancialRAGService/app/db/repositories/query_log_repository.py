"""Repository for RAG query logs."""

from datetime import datetime

from sqlalchemy import func, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import RagQueryLog


class QueryLogRepository:
    """Data access for persisted RAG Q&A logs."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def create(
        self,
        *,
        fund_id: str,
        tenant_id: str,
        user_id: str | None,
        conversation_id: str | None,
        question: str,
        answer: str,
        confidence: float,
        latency_ms: float | None,
        sources: list[dict],
        language: str = "en",
    ) -> RagQueryLog:
        item = RagQueryLog(
            fund_id=fund_id,
            tenant_id=tenant_id,
            user_id=user_id,
            conversation_id=conversation_id,
            question=question,
            answer=answer,
            confidence=confidence,
            latency_ms=latency_ms,
            source_count=len(sources),
            language=language,
            sources=sources,
        )
        self._session.add(item)
        await self._session.commit()
        await self._session.refresh(item)
        return item

    async def count_all(self) -> int:
        result = await self._session.execute(select(func.count(RagQueryLog.id)))
        return int(result.scalar_one() or 0)

    async def count_since(self, since: datetime) -> int:
        result = await self._session.execute(
            select(func.count(RagQueryLog.id)).where(RagQueryLog.created_at >= since)
        )
        return int(result.scalar_one() or 0)
