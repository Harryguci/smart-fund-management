"""Repository for RAG documents."""

from datetime import datetime, timezone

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
        tenant_id: str,
        title: str,
        storage_path: str,
        doc_type: str = "pdf",
        status: str = "processing",
        uploaded_by: str | None = None,
    ) -> RagDocument:
        doc = RagDocument(
            id=doc_id,
            fund_id=fund_id,
            tenant_id=tenant_id,
            title=title,
            storage_path=storage_path,
            doc_type=doc_type,
            status=status,
            uploaded_by=uploaded_by,
        )
        self._session.add(doc)
        await self._session.commit()
        await self._session.refresh(doc)
        return doc

    async def get_by_id(self, doc_id: str, *, tenant_id: str | None = None) -> RagDocument | None:
        stmt = select(RagDocument).where(RagDocument.id == doc_id)
        if tenant_id:
            stmt = stmt.where(RagDocument.tenant_id == tenant_id)
        result = await self._session.execute(
            stmt
        )
        return result.scalar_one_or_none()

    async def list_by_fund(self, fund_id: str, *, tenant_id: str) -> list[RagDocument]:
        result = await self._session.execute(
            select(RagDocument)
            .where(RagDocument.fund_id == fund_id)
            .where(RagDocument.tenant_id == tenant_id)
            .order_by(RagDocument.uploaded_at.desc())
        )
        return list(result.scalars().all())

    async def mark_ready(self, doc_id: str) -> None:
        doc = await self.get_by_id(doc_id)
        if not doc:
            return
        doc.status = "ready"
        doc.error_message = None
        doc.processed_at = datetime.now(timezone.utc)
        await self._session.commit()

    async def mark_failed(self, doc_id: str, error_message: str) -> None:
        doc = await self.get_by_id(doc_id)
        if not doc:
            return
        doc.status = "failed"
        doc.error_message = error_message[:4000]
        doc.processed_at = datetime.now(timezone.utc)
        await self._session.commit()

    async def delete_by_id(self, doc_id: str, *, tenant_id: str | None = None) -> bool:
        stmt = delete(RagDocument).where(RagDocument.id == doc_id)
        if tenant_id:
            stmt = stmt.where(RagDocument.tenant_id == tenant_id)
        result = await self._session.execute(stmt)
        await self._session.commit()
        return result.rowcount > 0
