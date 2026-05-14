"""Celery application configuration for PriceForecastingService."""

from __future__ import annotations

from celery import Celery

from app.core.config import settings


celery_app = Celery(
    "price_forecasting_service",
    broker=settings.CELERY_BROKER_URL,
    backend=settings.CELERY_RESULT_BACKEND,
)

celery_app.conf.update(
    task_serializer="json",
    accept_content=["json"],
    result_serializer="json",
    timezone="UTC",
    enable_utc=True,
    beat_schedule={
        "recommendations-scan-due-settings": {
            "task": "recommendations.scan_due_settings",
            "schedule": settings.RECOMMENDATION_SCHEDULER_POLL_MINUTES * 60,
        }
    },
)

celery_app.autodiscover_tasks(
    packages=["app.workers"],
)
