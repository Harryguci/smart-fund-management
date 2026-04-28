import os
import asyncio
import asyncpg
from dotenv import load_dotenv

async def fix_db():
    # Load .env from the current directory
    env_path = os.path.join(os.getcwd(), '.env')
    print(f"Loading environment from {env_path}")
    load_dotenv(env_path)

    db_url = os.getenv('DATABASE_URL')
    if not db_url:
        print("Error: DATABASE_URL not found in .env")
        return

    # Ensure it's a standard postgres url for asyncpg
    db_url = db_url.replace("postgresql+asyncpg://", "postgresql://")
    
    try:
        print(f"Connecting to database...")
        conn = await asyncpg.connect(db_url)
        
        print("Dropping old index...")
        await conn.execute("DROP INDEX IF EXISTS rag.ix_rag_chunks_embedding;")
        
        print("Clearing old 1536-dim data...")
        await conn.execute("TRUNCATE rag.rag_chunks;")
        
        print("Altering column to 1024 dimensions...")
        await conn.execute("ALTER TABLE rag.rag_chunks ALTER COLUMN embedding TYPE vector(1024);")
        
        print("Recreating HNSW index for 1024 dimensions...")
        await conn.execute("""
            CREATE INDEX ix_rag_chunks_embedding ON rag.rag_chunks 
            USING hnsw (embedding vector_cosine_ops) 
            WITH (m = 16, ef_construction = 64);
        """)
        
        print("\nSUCCESS: Database is now ready for 1024-dim embeddings!")
        await conn.close()

    except Exception as e:
        print(f"\nERROR: {e}")

if __name__ == "__main__":
    asyncio.run(fix_db())
