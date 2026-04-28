"""Check chunk embeddings - NULL count and dimension."""
import asyncio
from sqlalchemy.ext.asyncio import create_async_engine
from sqlalchemy import text

async def check():
    engine = create_async_engine('postgresql+asyncpg://sfms:changeme_postgres@localhost:5432/sfms_rag')
    async with engine.connect() as conn:
        # NULL embedding count
        r = await conn.execute(text("SELECT COUNT(*) FROM rag.rag_chunks WHERE embedding IS NULL"))
        print(f"Chunks with NULL embedding: {r.scalar()}")

        r = await conn.execute(text("SELECT COUNT(*) FROM rag.rag_chunks WHERE embedding IS NOT NULL"))
        print(f"Chunks with NOT NULL embedding: {r.scalar()}")

        # Embedding dimension using pgvector's vector_dims()
        r = await conn.execute(text("SELECT vector_dims(embedding) FROM rag.rag_chunks WHERE embedding IS NOT NULL LIMIT 1"))
        dim = r.scalar()
        print(f"Embedding dimension (vector_dims): {dim}")

        # Sample the first non-null embedding text to see its structure
        r = await conn.execute(text("SELECT embedding::text FROM rag.rag_chunks WHERE embedding IS NOT NULL LIMIT 1"))
        emb_text = r.scalar()
        if emb_text:
            print(f"First 200 chars of embedding: {emb_text[:200]}...")

        # Check document_id for chunks
        r = await conn.execute(text("""
            SELECT d.id::text, d.fund_id, d.tenant_id, d.status, 
                   COUNT(c.id) as chunk_count,
                   SUM(CASE WHEN c.embedding IS NULL THEN 1 ELSE 0 END) as null_emb_count
            FROM rag.rag_documents d
            LEFT JOIN rag.rag_chunks c ON c.document_id = d.id
            GROUP BY d.id, d.fund_id, d.tenant_id, d.status
        """))
        print("\n=== Document summary with chunk status ===")
        for row in r:
            print(f"  doc_id={row[0][:20]}... fund={row[1]} tenant={row[2]} status={row[3]} chunks={row[4]} null_emb={row[5]}")

    await engine.dispose()
    print('Done.')

asyncio.run(check())
