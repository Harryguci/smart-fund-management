"""
Re-embed all chunks with NULL embeddings.
Uses single-text embeddings for reliability with long texts.
"""
import asyncio
import json
import sys
import time

import httpx

EMBEDDING_URL = "http://localhost:8002/v1/embeddings"
DATABASE_URL = "postgresql+asyncpg://sfms:changeme_postgres@localhost:5432/sfms_rag"

async def embed_text(text: str, client: httpx.AsyncClient) -> list[float]:
    """Embed a single text."""
    resp = await client.post(
        EMBEDDING_URL,
        json={"input": [text], "model": "BAAI/bge-large-en-v1.5"},
        timeout=60.0,
    )
    resp.raise_for_status()
    return resp.json()["data"][0]["embedding"]


async def fix():
    from sqlalchemy.ext.asyncio import create_async_engine, AsyncSession
    from sqlalchemy import text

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

        async with httpx.AsyncClient(timeout=60.0) as client:
            fixed = 0
            for i, row in enumerate(rows):
                chunk_id = str(row[0])
                content = str(row[1])
                
                print(f"[{i+1}/{total}] Embedding chunk {chunk_id[:8]}... ({len(content)} chars)", flush=True)
                
                try:
                    emb = await embed_text(content, client)
                except Exception as e:
                    print(f"  ERROR: {e}", flush=True)
                    continue
                
                await session.execute(
                    text("UPDATE rag.rag_chunks SET embedding = :emb WHERE id = :id"),
                    {"id": chunk_id, "emb": json.dumps(emb)}
                )
                await session.commit()
                fixed += 1
                
                if fixed % 10 == 0:
                    print(f"  Progress: {fixed}/{total}", flush=True)
        
        print(f"Success! Fixed {fixed} chunks.")
    
    await engine.dispose()


if __name__ == "__main__":
    asyncio.run(fix())
