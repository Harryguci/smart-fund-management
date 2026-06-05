"""Database model for SentimentAggregate."""

from sqlalchemy import Column, DateTime, Float, Integer, String

from app.db.session import Base


class SentimentAggregate(Base):
    __tablename__ = "sentiment_aggregates"

    ticker = Column(String, primary_key=True)
    period_type = Column(String, primary_key=True)
    period_start = Column(DateTime, primary_key=True)
    period_end = Column(DateTime, nullable=False)

    sentiment = Column(String, nullable=False)
    confidence = Column(Float, nullable=False)
    bullish_score = Column(Float, nullable=False)
    bearish_score = Column(Float, nullable=False)
    neutral_score = Column(Float, nullable=False)

    article_count = Column(Integer, nullable=False, default=0)
