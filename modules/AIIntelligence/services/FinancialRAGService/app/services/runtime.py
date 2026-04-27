"""Runtime singletons (deprecated).

The in-process ingestion queue has been replaced by Celery.
This module is kept for backward compatibility; the singleton
ingestion_queue instance is now a Celery-dispatched shim.
"""

from app.core.config import settings
from app.services.ingestion_queue import IngestionQueue

ingestion_queue = IngestionQueue(worker_count=settings.INGESTION_WORKERS)
