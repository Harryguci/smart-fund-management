"""Celery application for distributed document ingestion tasks.

This replaces the previous in-process asyncio.Queue-based ingestion.
Celery workers can be scaled horizontally across multiple containers/nodes.
"""

from celery import Celery

from app.core.config import settings

celery_app = Celery(
    "rag_ingestion",
    broker=settings.CELERY_BROKER_URL,
    backend=settings.CELERY_RESULT_BACKEND,
    include=["app.tasks.ingestion_tasks"],
)

celery_app.conf.update(
    task_serializer="json",
    accept_content=["json"],
    result_serializer="json",
    timezone="UTC",
    enable_utc=True,
    task_track_started=True,
    task_acks_late=True,          # Re-deliver if worker crashes
    task_reject_on_worker_lost=True,
    worker_prefetch_multiplier=1, # Fair distribution across workers
    task_soft_time_limit=settings.CELERY_TASK_SOFT_TIME_LIMIT_SECONDS,
    task_time_limit=settings.CELERY_TASK_TIME_LIMIT_SECONDS,
    result_expires=86400,         # Results expire after 1 day
)
