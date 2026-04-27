"""Document ingestion dispatcher.

This module now acts as a thin wrapper that dispatches ingestion jobs
to the Celery task queue instead of doing inline processing.

The actual chunking, embedding, and persistence logic lives in
app/tasks/ingestion_tasks.py so that it can run in distributed workers.
"""

import logging

from app.core.config import settings
from app.tasks.ingestion_tasks import ingest_document_task

logger = logging.getLogger(__name__)


async def ingest_document(
    *,
    doc_id: str,
    fund_id: str,
    tenant_id: str,
    title: str,
    storage_path: str,
    session,  # Kept for backward compatibility; Celery manages its own DB session
) -> bool:
    """
    Dispatch a document ingestion job to Celery.

    This is a non-blocking call that returns immediately. The actual
    processing (chunking, embedding, persistence) happens in a Celery
    worker, which can be scaled horizontally.

    Returns True if the task was successfully dispatched.
    """
    logger.info(
        "Dispatching ingestion for doc_id=%s fund_id=%s title=%s",
        doc_id,
        fund_id,
        title,
    )

    try:
        ingest_document_task.delay(
            doc_id=doc_id,
            fund_id=fund_id,
            tenant_id=tenant_id,
            title=title,
            storage_path=storage_path,
        )
        logger.info("Successfully dispatched ingestion task for %s", doc_id)
        return True
    except Exception as e:
        logger.error(
            "Failed to dispatch ingestion task for %s: %s",
            doc_id,
            e,
            exc_info=True,
        )
        return False
