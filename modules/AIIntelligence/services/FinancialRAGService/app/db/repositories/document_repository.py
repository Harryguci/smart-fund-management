"""Repository for RAG documents."""

from sqlalchemy import delete, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import RagDocument


class DocumentRepository:
    """Data access for RAG documents."""

    def __init__(self, session: AsyncSession):
        self._session = session

    async def create(
        self,
        *,
        doc_id: str,
        fund_id: str,
        title: str,
        storage_path: str,
        doc_type: str = "pdf",
    ) -> RagDocument:
        doc = RagDocument(
            id=doc_id,
            fund_id=fund_id,
            title=title,
            storage_path=storage_path,
            doc_type=doc_type,
        )
        self._session.add(doc)
        await self._session.commit()
        await self._session.refresh(doc)
        return doc

    async def get_by_id(self, doc_id: str) -> RagDocument | None:
        result = await self._session.execute(
            select(RagDocument).where(RagDocument.id == doc_id)
        )
        return result.scalar_one_or_none()

    async def list_by_fund(self, fund_id: str) -> list[RagDocument]:
        result = await self._session.execute(
            select(RagDocument)
            .where(RagDocument.fund_id == fund_id)
            .order_by(RagDocument.uploaded_at.desc())
        )
        return list(result.scalars().all())

    async def delete_by_id(self, doc_id: str) -> bool:
        result = await self._session.execute(delete(RagDocument).where(RagDocument.id == doc_id))
        await self._session.commit()
        return result.rowcount > 0
