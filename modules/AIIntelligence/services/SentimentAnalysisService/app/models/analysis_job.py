"""Database model for AnalysisJob."""

from datetime import datetime
import uuid

from sqlalchemy import Column, DateTime, JSON, String

from app.db.session import Base


class AnalysisJob(Base):
    __tablename__ = "analysis_jobs"

    id = Column(String, primary_key=True, default=lambda: str(uuid.uuid4()))
    job_type = Column(String, nullable=False)
    status = Column(String, nullable=False, default="queued")
    payload = Column(JSON, nullable=False, default=dict)

    queued_at = Column(DateTime, default=datetime.utcnow)
    started_at = Column(DateTime, nullable=True)
    completed_at = Column(DateTime, nullable=True)
