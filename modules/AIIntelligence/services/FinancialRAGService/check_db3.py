"""Check document errors, alembic version, and column structure."""
import asyncio
from sqlalchemy.ext.asyncio import create_async_engine
from sqlalchemy import text

async def check():
    engine = create_async_engine('postgresql+asyncpg://sfms:changeme_postgres@localhost:5432/sfms_rag')
    async with engine.connect() as conn:
        r = await conn.execute(text('SELECT id::text, title, error_message, status FROM rag.rag_documents'))
        print('=== Documents ===')
        for row in r:
            print(f'ID={row[0][:20]}...')
            print(f'  title={row[1][:60]}')
            print(f'  status={row[3]}')
            print(f'  error={row[2]}')
        
        r = await conn.execute(text('SELECT version_num FROM alembic_version'))
        print(f'\nAlembic version: {r.scalar()}')
        
        r = await conn.execute(text("""
            SELECT column_name, udt_name
            FROM information_schema.columns
            WHERE table_schema = 'rag' AND table_name = 'rag_chunks'
            AND column_name IN ('embedding', 'embedding_v2')
            ORDER BY column_name
        """))
        print('Chunks columns:')
        for row in r:
            print(f'  {row[0]} type={row[1]}')
    await engine.dispose()

asyncio.run(check())
