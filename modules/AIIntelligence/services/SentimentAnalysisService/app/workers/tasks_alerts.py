"""Celery tasks for sentiment shift detection (minimal stub)."""

from __future__ import annotations

from celery import shared_task


@shared_task(name="alerts.detect_sentiment_shifts")
def detect_sentiment_shifts() -> int:
    """Placeholder task for detecting sentiment shifts.

    A full implementation will:
    - Read recent vs baseline sentiment aggregates from the database.
    - Create sentiment_alerts entries for significant changes.
    - Optionally publish `sentiment.shift_detected` events to RabbitMQ.

    For Phase 1 background jobs this stub is provided so scheduling
    and wiring can be validated without full analytics.
    """
    # No-op for now; return 0 alerts detected.
    return 0

