from sqlalchemy import Column, Date, DateTime, Float, JSON, String

from app.db.session import Base


class TickerFeature(Base):
    """Ticker features in the SmartFund_ETL feature store."""

    __tablename__ = "ticker_features"

    ticker = Column(String, primary_key=True)
    date = Column(Date, primary_key=True)
    rsi_14 = Column(Float, nullable=True)
    macd = Column(Float, nullable=True)
    sentiment_score = Column(Float, nullable=True)
    embedding = Column(JSON, nullable=True)
    processed_at = Column(DateTime, nullable=False)
