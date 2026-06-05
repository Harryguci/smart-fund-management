from sqlalchemy import Column, String, Date, Float, DateTime, JSON, ForeignKey, Integer, Boolean, Text, BigInteger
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
    forecast_tier = Column(String(16), nullable=True, index=True)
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
    content = Column(Text, nullable=False)
    
    # Metadata for the report (e.g. sentiment score used, technical signal detected)
    metadata_json = Column(JSON, nullable=True)
    
    # Link to a specific forecast if relevant
    forecast_id = Column(Integer, ForeignKey("price_forecast_results.id"), nullable=True)
    
    # Path to the generated .docx physical file
    file_path = Column(String, nullable=True)
    
    # Generation status: pending, completed, failed
    status = Column(String, nullable=False, default="completed")
    
    # Error message if generation failed
    error_message = Column(String, nullable=True)


class AnalysisSchedulerSettings(Base):
    """Settings for the scheduled AI analysis report generation."""
    
    __tablename__ = "analysis_scheduler_settings"

    id = Column(Integer, primary_key=True, autoincrement=True)
    enabled = Column(Boolean, nullable=False, default=True)
    cron_expression = Column(String, nullable=False, default="0 6 * * 1-5")
    
    # JSON array of symbols, or ["*"] for all active symbols
    symbol_filter = Column(JSON, nullable=False, default=["*"])
    
    last_run_at = Column(DateTime, nullable=True)
    updated_at = Column(DateTime, nullable=False)


class ForecastModelRecord(Base):
    """Trained deep learning model metadata (TFT, PatchTST, ensemble)."""
    
    __tablename__ = "forecast_model_records"

    id = Column(Integer, primary_key=True, autoincrement=True)
    model_version = Column(String, nullable=False, index=True)
    model_type = Column(String, nullable=False, index=True)  # "transformer-tft", "patchtst", "ensemble"
    checkpoint_path = Column(String, nullable=False)
    
    # JSON array of symbol strings
    symbols_trained = Column(JSON, nullable=False, default=[])
    
    # JSON dicts of training metrics
    train_metrics = Column(JSON, nullable=True)
    val_metrics = Column(JSON, nullable=True)
    
    # JSON dict of hyperparameters used
    hyperparams = Column(JSON, nullable=True)
    
    # Status: training, completed, failed
    status = Column(String, nullable=False, default="training")
    error_message = Column(String, nullable=True)
    
    created_at = Column(DateTime, nullable=False)
