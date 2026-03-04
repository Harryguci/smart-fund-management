"""Celery application configuration for SentimentAnalysisService.

This module defines the Celery app used by background workers.
It uses Redis as the broker and result backend, configured via
environment variables exposed through ``app.core.config.settings``.
"""

from __future__ import annotations

from celery import Celery

from app.core.config import settings


celery_app = Celery(
    "sentiment_analysis_service",
    broker=settings.CELERY_BROKER_URL,
    backend=settings.CELERY_RESULT_BACKEND,
)

celery_app.conf.update(
    task_serializer="json",
    accept_content=["json"],
    result_serializer="json",
    timezone="UTC",
    enable_utc=True,
)

# Autodiscover tasks inside the app.workers package
celery_app.autodiscover_tasks(
    packages=["app.workers"],
)

