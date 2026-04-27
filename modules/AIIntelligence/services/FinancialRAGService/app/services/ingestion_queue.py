"""Ingestion queue dispatcher - delegates to Celery.

Previously used an in-process asyncio.Queue, now replaced by Celery's
distributed task queue for horizontal scalability and persistence.

This module is kept as a compatibility shim so that existing callers
in the API layer (app/api/v1/endpoints/rag.py) continue to work without
changes. The actual queue logic now lives in app/tasks/.
"""

from __future__ import annotations

import logging
from dataclasses import dataclass

from app.tasks.ingestion_tasks import ingest_document_task

logger = logging.getLogger(__name__)


@dataclass
class IngestionJob:
    doc_id: str
    fund_id: str
    tenant_id: str
    title: str
    storage_path: str


class IngestionQueue:
    """
    Compatibility shim that dispatches to Celery.

    The start/stop methods are no-ops since Celery manages its own lifecycle.
    """

    def __init__(self, worker_count: int = 4) -> None:
        self._worker_count = max(1, worker_count)
        logger.info(
            "IngestionQueue initialized (dispatches to Celery, %d workers configured)",
            self._worker_count,
        )

    async def start(self) -> None:
        """No-op: Celery manages its own worker lifecycle."""
        logger.info("IngestionQueue using Celery backend (start no-op)")

    async def stop(self) -> None:
        """No-op: Celery manages its own worker lifecycle."""
        logger.info("IngestionQueue using Celery backend (stop no-op)")

    async def enqueue(self, job: IngestionJob) -> None:
        """Dispatch a job to Celery."""
        logger.info(
            "Dispatching ingestion job via Celery: doc_id=%s fund_id=%s",
            job.doc_id,
            job.fund_id,
        )
        try:
            ingest_document_task.delay(
                doc_id=job.doc_id,
                fund_id=job.fund_id,
                tenant_id=job.tenant_id,
                title=job.title,
                storage_path=job.storage_path,
            )
        except Exception as e:
            logger.error(
                "Failed to enqueue ingestion job %s via Celery: %s",
                job.doc_id,
                e,
                exc_info=True,
            )
