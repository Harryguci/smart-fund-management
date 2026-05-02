from sqlalchemy import Column, String, Date, Float, DateTime, JSON, ForeignKey, Integer
from sqlalchemy.orm import relationship
from app.db.session import Base

class TickerFeature(Base):
    __tablename__ = "ticker_features"

    ticker = Column(String, primary_key=True)
    date = Column(Date, primary_key=True)
    rsi_14 = Column(Float, nullable=True)
    macd = Column(Float, nullable=True)
    sentiment_score = Column(Float, nullable=True)
    embedding = Column(JSON, nullable=True) # Using JSON for general vector storage if pgvector is not explicitly used via SQLAlchemy
    processed_at = Column(DateTime, nullable=False)

class PriceForecastResult(Base):
    __tablename__ = "price_forecast_results"

    id = Column(Integer, primary_key=True, autoincrement=True)
    symbol = Column(String, nullable=False, index=True)
    generated_at = Column(DateTime, nullable=False, index=True)
    horizon_days = Column(Integer, nullable=False)
    model_version = Column(String, nullable=False)
    current_price = Column(Float, nullable=False)
    
    # Store points as JSON for simplicity in this service
    forecast_data = Column(JSON, nullable=False) 
    
    confidence_level = Column(Float, default=0.95)

class AnalysisReport(Base):
    __tablename__ = "analysis_reports"

    id = Column(Integer, primary_key=True, autoincrement=True)
    symbol = Column(String, nullable=False, index=True)
    generated_at = Column(DateTime, nullable=False, index=True)
    
    # The narrative content (Markdown)
    content = Column(String, nullable=False)
    
    # Metadata for the report (e.g. sentiment score used, technical signal detected)
    metadata_json = Column(JSON, nullable=True)
    
    # Link to a specific forecast if relevant
    forecast_id = Column(Integer, ForeignKey("price_forecast_results.id"), nullable=True)
