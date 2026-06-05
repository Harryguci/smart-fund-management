"""Database model for SentimentResult."""

from datetime import datetime
import uuid

from sqlalchemy import Column, DateTime, Float, Integer, String

from app.db.session import Base


class SentimentResult(Base):
    __tablename__ = "sentiment_results"

    id = Column(String, primary_key=True, default=lambda: str(uuid.uuid4()))
    ticker = Column(String, nullable=False, index=True)
    text_hash = Column(String, nullable=True)

    sentiment = Column(String, nullable=False)
    bullish_score = Column(Float, nullable=False)
    bearish_score = Column(Float, nullable=False)
    neutral_score = Column(Float, nullable=False)

    article_count = Column(Integer, nullable=True)
    source_type = Column(String, nullable=False, default="ticker")
    provider = Column(String, nullable=True)
    created_at = Column(DateTime, nullable=False, default=datetime.utcnow)
