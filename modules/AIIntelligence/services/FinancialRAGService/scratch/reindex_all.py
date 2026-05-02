import asyncio
import sys
import os
from sqlalchemy import select

# Add the current directory to sys.path to import app
sys.path.append(os.getcwd())

from app.db.session import AsyncSessionLocal
from app.db.models import RagDocument
from app.services.ingestion_queue import IngestionJob
from app.services.runtime import ingestion_queue

async def reindex_all():
    if AsyncSessionLocal is None:
        print("❌ Error: Database is not configured. Check your .env file.")
        return

    print("🔍 Fetching documents for re-indexing...")
    async with AsyncSessionLocal() as session:
        try:
            result = await session.execute(select(RagDocument))
            docs = result.scalars().all()
        except Exception as e:
            print(f"❌ Error fetching documents: {e}")
            return
        
        if not docs:
            print("ℹ️ No documents found in database.")
            return

        print(f"🚀 Found {len(docs)} documents. Enqueueing for ingestion...")
        
        for doc in docs:
            print(f"  - Enqueueing: {doc.title} (ID: {doc.id})")
            try:
                await ingestion_queue.enqueue(
                    IngestionJob(
                        doc_id=doc.id,
                        fund_id=doc.fund_id,
                        tenant_id=doc.tenant_id,
                        title=doc.title,
                        storage_path=doc.storage_path,
                    )
                )
            except Exception as e:
                print(f"  ⚠️ Failed to enqueue {doc.title}: {e}")
        
        print("\n✅ All documents have been sent to the background worker.")
        print("💡 Monitoring progress: You can check worker logs with 'docker logs -f sfms-rag-worker'")

if __name__ == "__main__":
    asyncio.run(reindex_all())
