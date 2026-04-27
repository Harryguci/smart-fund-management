"""Repository for RAG chunks with vector search."""

from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import RagChunk, RagDocument


class ChunkRepository:
    """Data access for RAG chunks including similarity search."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def insert_many(
        self,
        *,
        document_id: str,
        chunks: list[tuple[int, str, list[float]]],
    ) -> None:
        """Insert chunks with (page, content, embedding) for a document."""
        from uuid import uuid4

        for idx, (page, content, embedding) in enumerate(chunks):
            chunk = RagChunk(
                id=str(uuid4()),
                document_id=document_id,
                content=content,
                page=page,
                chunk_index=idx,
                embedding=embedding,
            )
            self._session.add(chunk)
        await self._session.commit()

    async def search_similar(
        self,
        *,
        fund_id: str,
        tenant_id: str,
        query_embedding: list[float],
        top_k: int = 5,
    ) -> list[tuple[RagChunk, RagDocument, float]]:
        """
        Return top_k chunks most similar to query_embedding for the fund.
        Uses cosine distance (<=>).
        """
        score_expr = RagChunk.embedding.cosine_distance(query_embedding).label("score")
        stmt = (
            select(RagChunk, RagDocument, score_expr)
            .join(RagDocument, RagChunk.document_id == RagDocument.id)
            .where(RagDocument.fund_id == fund_id)
            .where(RagDocument.tenant_id == tenant_id)
            .where(RagDocument.status == "ready")
            .where(RagChunk.embedding.isnot(None))
            .order_by(RagChunk.embedding.cosine_distance(query_embedding))
            .limit(top_k)
        )
        result = await self._session.execute(stmt)
        rows = result.all()
        return [(c, d, float(score)) for c, d, score in rows]

    async def count_by_fund(self, fund_id: str, *, tenant_id: str) -> int:
        from sqlalchemy import func

        stmt = (
            select(func.count(RagChunk.id))
            .join(RagDocument, RagChunk.document_id == RagDocument.id)
            .where(RagDocument.fund_id == fund_id)
            .where(RagDocument.tenant_id == tenant_id)
            .where(RagDocument.status == "ready")
        )
        result = await self._session.execute(stmt)
        return result.scalar() or 0
