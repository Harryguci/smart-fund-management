import asyncio
from sqlalchemy import text
from app.db.session import engine

async def fix_database():
    if engine is None:
        print("Engine not configured")
        return
    async with engine.connect() as conn:
        print("Dropping index...")
        await conn.execute(text("DROP INDEX IF EXISTS rag.ix_rag_chunks_embedding;"))
        print("Altering column type to vector(1024)...")
        # We also need to cast if there's data, but here we likely want to clear old data anyway
        # or just truncate since it's a dev environment and data is invalid now.
        await conn.execute(text("TRUNCATE rag.rag_chunks;")) 
        await conn.execute(text("ALTER TABLE rag.rag_chunks ALTER COLUMN embedding TYPE vector(1024);"))
        print("Recreating index...")
        await conn.execute(text("""
            CREATE INDEX ix_rag_chunks_embedding ON rag.rag_chunks 
            USING hnsw (embedding vector_cosine_ops) 
            WITH (m = 16, ef_construction = 64);
        """))
        await conn.commit()
        print("Database fixed successfully!")

if __name__ == "__main__":
    asyncio.run(fix_database())
