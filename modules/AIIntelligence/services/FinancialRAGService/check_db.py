"""Quick DB check - documents and chunks."""
import asyncio
from sqlalchemy.ext.asyncio import create_async_engine
from sqlalchemy import text

async def check():
    engine = create_async_engine('postgresql+asyncpg://sfms:changeme_postgres@localhost:5432/sfms_rag')
    async with engine.connect() as conn:
        # Documents
        result = await conn.execute(text('SELECT id::text, fund_id, tenant_id, title, status FROM rag.rag_documents'))
        print('=== Documents ===')
        rowcount = 0
        for row in result:
            print(f"  id={row[0][:20]}... fund_id={row[1]} tenant={row[2]} title={row[3]} status={row[4]}")
            rowcount += 1
        print(f"  Total: {rowcount} documents")

        # Chunk counts
        result = await conn.execute(text('SELECT document_id::text, COUNT(*) FROM rag.rag_chunks GROUP BY document_id'))
        print('=== Chunk counts ===')
        for row in result:
            print(f"  doc_id={row[0][:20]}... count={row[1]}")

        # Total chunks
        result = await conn.execute(text('SELECT COUNT(*) FROM rag.rag_chunks'))
        total = result.scalar()
        print(f"  Total chunks: {total}")

        # Embedding dimension
        result = await conn.execute(text('SELECT cardinality(embedding) as dim FROM rag.rag_chunks LIMIT 1'))
        dim = result.scalar()
        print(f"  Embedding dimension: {dim}")
        
    await engine.dispose()
    print('Done.')

asyncio.run(check())
