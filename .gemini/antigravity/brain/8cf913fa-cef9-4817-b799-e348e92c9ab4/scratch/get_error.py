import asyncio
from sqlalchemy import select
from app.db.session import AsyncSessionLocal
from app.db.models import RagDocument

async def get_latest_error():
    if AsyncSessionLocal is None:
        print("DB not configured")
        return
    async with AsyncSessionLocal() as session:
        stmt = select(RagDocument).order_by(RagDocument.uploaded_at.desc()).limit(1)
        result = await session.execute(stmt)
        doc = result.scalar()
        if doc:
            print(f"Doc ID: {doc.id}")
            print(f"Status: {doc.status}")
            print(f"Error: {doc.error_message}")
        else:
            print("No documents found")

if __name__ == "__main__":
    asyncio.run(get_latest_error())
