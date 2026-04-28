"""Script to check DB state and clean up failed documents after migration."""
import sys
import asyncio
sys.path.insert(0, r'e:\Finace\SmartFund\modules\AIIntelligence\services\FinancialRAGService')

from app.db.session import AsyncSessionLocal
from sqlalchemy import text


async def main():
    async with AsyncSessionLocal() as session:
        # Check documents
        result = await session.execute(text('SELECT id, title, status, error_message FROM rag.rag_documents'))
        docs = result.all()
        print('=== Current Documents ===')
        for d in docs:
            err = str(d.error_message)[:60] if d.error_message else None
            print(f'  id={str(d.id)[:20]} title={d.title} status={d.status} error={err}')

        # Check chunks
        result = await session.execute(text('SELECT COUNT(*) FROM rag.rag_chunks'))
        print(f'\nTotal chunks: {result.scalar()}')

        # Check embedding column dim
        result = await session.execute(text(
            "SELECT column_name, udt_name, numeric_precision "
            "FROM information_schema.columns "
            "WHERE table_schema='rag' AND table_name='rag_chunks' AND column_name='embedding'"
        ))
        col = result.one_or_none()
        print(f'Embedding column info: {col}')

        # Delete failed documents (cascade will remove their chunks)
        result = await session.execute(text("DELETE FROM rag.rag_documents WHERE status = 'failed'"))
        deleted = result.rowcount
        await session.commit()
        print(f'\nDeleted {deleted} failed documents (and their chunks via cascade)')

        # Verify remaining
        result = await session.execute(text('SELECT id, title, status FROM rag.rag_documents'))
        remaining = result.all()
        print(f'Remaining documents: {len(remaining)}')
        for d in remaining:
            print(f'  id={str(d.id)[:20]} title={d.title} status={d.status}')


asyncio.run(main())
