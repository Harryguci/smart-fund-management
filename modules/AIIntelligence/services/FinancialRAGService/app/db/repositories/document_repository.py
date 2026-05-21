"""Repository for RAG documents."""

from datetime import datetime, timezone

from sqlalchemy import delete, distinct, func, or_, select
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.models import RagDocument
from app.services.investor_fund_access_client import INVESTOR_PRIVATE_DOC_TYPE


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

    async def list_by_fund(
        self,
        fund_id: str,
        *,
        tenant_id: str,
        investor_user_id: str | None = None,
    ) -> list[RagDocument]:
        stmt = (
            select(RagDocument)
            .where(RagDocument.fund_id == fund_id)
            .where(RagDocument.tenant_id == tenant_id)
        )
        if investor_user_id:
            stmt = stmt.where(
                or_(
                    RagDocument.doc_type != INVESTOR_PRIVATE_DOC_TYPE,
                    RagDocument.uploaded_by == investor_user_id,
                )
            )
        stmt = stmt.order_by(RagDocument.uploaded_at.desc())
        result = await self._session.execute(stmt)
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

    async def count_ready_public_documents(self) -> int:
        stmt = select(func.count(RagDocument.id)).where(
            RagDocument.status == "ready",
            RagDocument.doc_type != INVESTOR_PRIVATE_DOC_TYPE,
        )
        result = await self._session.execute(stmt)
        return int(result.scalar_one() or 0)

    async def count_public_funds_with_ready_documents(self) -> int:
        stmt = select(func.count(distinct(RagDocument.fund_id))).where(
            RagDocument.status == "ready",
            RagDocument.doc_type != INVESTOR_PRIVATE_DOC_TYPE,
        )
        result = await self._session.execute(stmt)
        return int(result.scalar_one() or 0)

    async def list_public_funds(self) -> list[tuple[str, int]]:
        stmt = (
            select(RagDocument.fund_id, func.count(RagDocument.id))
            .where(
                RagDocument.status == "ready",
                RagDocument.doc_type != INVESTOR_PRIVATE_DOC_TYPE,
            )
            .group_by(RagDocument.fund_id)
            .order_by(RagDocument.fund_id.asc())
        )
        result = await self._session.execute(stmt)
        return [(str(row[0]), int(row[1] or 0)) for row in result.all()]

    async def resolve_public_fund_tenant(self, fund_id: str) -> str | None:
        stmt = (
            select(RagDocument.tenant_id)
            .where(
                RagDocument.fund_id == fund_id,
                RagDocument.status == "ready",
                RagDocument.doc_type != INVESTOR_PRIVATE_DOC_TYPE,
            )
            .limit(1)
        )
        result = await self._session.execute(stmt)
        return result.scalar_one_or_none()
