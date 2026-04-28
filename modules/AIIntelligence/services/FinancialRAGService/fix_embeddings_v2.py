"""
Standalone script: Re-embed chunks with NULL embeddings.

Migration 20260427_0004 dropped the old 1536-dim embedding column and renamed
embedding_v2 to embedding. All existing chunks lost their vectors.

This script:
1. Reads chunk text from DB
2. Calls self-hosted embedding service (port 8002)
3. Updates chunks with fresh embeddings
"""
import asyncio
import json
import sys

import httpx

EMBEDDING_URL = "http://localhost:8002/v1/embeddings"
DATABASE_URL = "postgresql+asyncpg://sfms:changeme_postgres@localhost:5432/sfms_rag"


async def embed_texts(texts: list[str]) -> list[list[float]]:
    """Call self-hosted embedding API."""
    async with httpx.AsyncClient(timeout=120.0) as client:
        resp = await client.post(
            EMBEDDING_URL,
            json={"input": texts, "model": "BAAI/bge-large-en-v1.5"},
        )
        resp.raise_for_status()
        data = resp.json()
        return [item["embedding"] for item in data["data"]]


async def fix():
    from sqlalchemy.ext.asyncio import create_async_engine, AsyncSession
    from sqlalchemy import text, select

    engine = create_async_engine(DATABASE_URL)
    
    async with AsyncSession(engine) as session:
        # Get all chunks with NULL embeddings from ready documents
        stmt = text("""
            SELECT c.id, c.content
            FROM rag.rag_chunks c
            JOIN rag.rag_documents d ON d.id = c.document_id
            WHERE d.status = 'ready'
              AND c.embedding IS NULL
            ORDER BY c.document_id, c.chunk_index
        """)
        result = await session.execute(stmt)
        rows = result.all()
        
        total = len(rows)
        print(f"Found {total} chunks with NULL embeddings")
        
        if total == 0:
            print("Nothing to fix!")
            return
        
        # Process in batches
        batch_size = 5
        fixed = 0
        
        for i in range(0, total, batch_size):
            batch = rows[i:i + batch_size]
            ids = [str(r[0]) for r in batch]
            texts = [str(r[1]) for r in batch]
            
            print(f"Batch {i//batch_size + 1}/{(total + batch_size - 1)//batch_size}: embedding {len(texts)} texts...")
            sys.stdout.flush()
            
            try:
                embeddings = await embed_texts(texts)
            except Exception as e:
                print(f"ERROR embedding batch at index {i}: {e}")
                import traceback
                traceback.print_exc()
                return
            
            print(f"  Got {len(embeddings)} embeddings")
            
            # Update each chunk
            for chunk_id, emb in zip(ids, embeddings):
                await session.execute(
                    text("UPDATE rag.rag_chunks SET embedding = :emb WHERE id = :id"),
                    {"id": chunk_id, "emb": json.dumps(emb)}
                )
            
            await session.commit()
            fixed += len(batch)
            print(f"  Fixed {fixed}/{total}")
        
        print(f"Success! Fixed {fixed} chunks.")
    
    await engine.dispose()


if __name__ == "__main__":
    asyncio.run(fix())
