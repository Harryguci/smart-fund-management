import asyncio
from sqlalchemy import text
from app.db.session import engine

async def check_column():
    if engine is None:
        print("Engine not configured")
        return
    async with engine.connect() as conn:
        result = await conn.execute(text("SELECT atttypmod FROM pg_attribute WHERE attrelid = 'rag.rag_chunks'::regclass AND attname = 'embedding';"))
        row = result.fetchone()
        if row:
            print(f"Column atttypmod: {row[0]}")
            # atttypmod for vector(N) is usually N
        else:
            print("Column not found")

if __name__ == "__main__":
    asyncio.run(check_column())
