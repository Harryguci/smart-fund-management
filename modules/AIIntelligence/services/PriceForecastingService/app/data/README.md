# Training Data Pipeline - Price Forecasting Service

## Overview

This data pipeline collects, processes, and manages training data for ML models in the Price Forecasting Service. The pipeline supports batch processing for model training and real-time data streaming for inference.

## Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                      Training Data Pipeline                          │
├─────────────────────────────────────────────────────────────────────┤
│                                                                     │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐             │
│  │   Data      │    │  Feature    │    │   Data      │             │
│  │  Collection │───►│ Engineering │───►│  Storage    │             │
│  │             │    │             │    │             │             │
│  └─────────────┘    └─────────────┘    └─────────────┘             │
│         │                   │                   │                   │
│         ▼                   ▼                   ▼                   │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐             │
│  │  Market     │    │ Technical   │    │  Parquet    │             │
│  │   Data      │    │ Indicators  │    │   Files     │             │
│  └─────────────┘    └─────────────┘    └─────────────┘             │
│                                                                     │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐             │
│  │ Fundamental │    │  Sentiment  │    │   Feature   │             │
│  │   Data      │    │   Data      │    │   Store     │             │
│  └─────────────┘    └─────────────┘    └─────────────┘             │
│                                                                     │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐             │
│  │  Data       │    │   Data      │    │  Model      │             │
│  │ Validation  │    │  Versioning │    │  Training   │             │
│  └─────────────┘    └─────────────┘    └─────────────┘             │
└─────────────────────────────────────────────────────────────────────┘
```

## Components

### 1. Data Collection

- **Market Data**: OHLCV prices, volume, corporate actions
- **Fundamental Data**: Financial statements, valuation metrics
- **Sentiment Data**: News sentiment, social media sentiment
- **Alternative Data**: Options data, macroeconomic indicators

### 2. Feature Engineering

- **Technical Indicators**: RSI, MACD, Bollinger Bands, etc.
- **Statistical Features**: Rolling statistics, volatility measures
- **Time-based Features**: Day of week, month, holidays, earnings seasons
- **Cross-asset Features**: Sector performance, market correlations

### 3. Data Storage

- **Raw Data**: Parquet files with timestamps
- **Processed Features**: Feature store with versioning
- **Training Datasets**: Pre-split datasets for model training
- **Metadata**: Data lineage and quality metrics

### 4. Data Quality & Validation

- **Schema Validation**: Ensure data conforms to expected schema
- **Quality Checks**: Missing values, outliers, consistency
- **Drift Detection**: Statistical tests for data distribution changes
- **Alerting**: Notifications for data quality issues

## Data Sources

### Internal Services

1. **MarketDataService**: Historical and real-time price data
2. **SentimentAnalysisService**: Market sentiment scores
3. **FinancialRAGService**: Fundamental analysis data

### External Sources

1. **Yahoo Finance API**: Backup data source
2. **Alpha Vantage**: Advanced market data
3. **FRED**: Macroeconomic indicators
4. **Twitter/X API**: Social sentiment (future)

## Implementation Plan

### Phase 1: Core Pipeline (Current)

- Basic data collection from MarketDataService
- Simple feature engineering (OHLCV + basic indicators)
- Local file storage (Parquet format)
- Basic validation

### Phase 2: Enhanced Features

- Advanced technical indicators
- Fundamental data integration
- Sentiment data integration
- Feature store implementation

### Phase 3: Production Ready

- Distributed storage (S3/MinIO)
- Data versioning (DVC/Delta Lake)
- Automated data quality monitoring
- CI/CD for data pipeline

## File Structure

```
app/data/
├── __init__.py
├── README.md
├── collectors/          # Data collection components
│   ├── __init__.py
│   ├── market_data.py
│   ├── sentiment_data.py
│   └── fundamental_data.py
├── processors/          # Data processing components
│   ├── __init__.py
│   ├── feature_engineer.py
│   ├── technical_indicators.py
│   └── time_features.py
├── storage/            # Data storage components
│   ├── __init__.py
│   ├── parquet_store.py
│   ├── feature_store.py
│   └── metadata_store.py
├── validation/         # Data quality components
│   ├── __init__.py
│   ├── schema_validator.py
│   ├── quality_checks.py
│   └── drift_detector.py
└── pipeline/          # Pipeline orchestration
    ├── __init__.py
    ├── training_pipeline.py
    ├── inference_pipeline.py
    └── orchestrator.py
```

## Usage Examples

### Collecting Data

```python
import asyncio
from app.data.collectors.market_data import MarketDataCollector
from app.data.processors.feature_engineer import FeatureEngineer

async def collect_and_process():
    # Collect data
    collector = MarketDataCollector()
    raw_data = await collector.collect_historical_data(
        symbol="AAPL",
        start_date="2023-01-01",
        end_date="2023-12-31",
        interval="1d"
    )

    # Process features
    engineer = FeatureEngineer()
    features = engineer.process(raw_data)

    print(f"Collected {len(raw_data)} rows, generated {len(features.columns)} features")
    return raw_data, features

# Run async function
raw_data, features = asyncio.run(collect_and_process())
```

### Using Data Storage

```python
from app.data.storage.parquet_store import ParquetDataStore
import pandas as pd

# Initialize data store
store = ParquetDataStore(base_path="./data")

# Save raw data
dates = pd.date_range(start='2023-01-01', end='2023-01-10', freq='D')
sample_data = pd.DataFrame({
    'open': range(100, 110),
    'high': range(105, 115),
    'low': range(95, 105),
    'close': range(102, 112),
    'volume': range(1000000, 1000010)
}, index=dates)

raw_path = store.save_raw_data(
    symbol="AAPL",
    data=sample_data,
    data_type="ohlcv",
    metadata={"source": "test"}
)

# Load data back
loaded_data = store.load_raw_data(symbol="AAPL", data_type="ohlcv", version="latest")
print(f"Loaded {len(loaded_data)} rows from {raw_path}")
```

### Data Quality Validation

```python
from app.data.validation.data_quality import DataQualityChecker
import pandas as pd

# Create data quality checker
checker = DataQualityChecker()

# Generate quality report for your data
report = checker.check_dataframe(your_dataframe)
print(f"Missing values: {report['missing_values']['total_missing']}")
print(f"Outliers detected: {len(report['outliers']['detected'])}")

# Validate if data is suitable for training
is_valid = checker.validate_for_training(your_dataframe)
print(f"Data suitable for training: {is_valid}")

# Generate detailed report
report_text = checker.generate_report(your_dataframe)
print(report_text)
```

### Running Full Training Pipeline

```python
import asyncio
from app.data.pipeline.training_pipeline import TrainingPipeline

async def run_training_pipeline():
    # Initialize pipeline
    pipeline = TrainingPipeline(
        enable_parallel_collection=True,
        max_workers=3
    )

    # Run complete pipeline
    results = await pipeline.run(
        symbols=["AAPL", "MSFT", "GOOGL"],
        start_date="2023-01-01",
        end_date="2023-12-31",
        interval="1d",
        save_raw_data=True,
        save_features=True,
        save_training_dataset=True,
        run_quality_checks=True,
        validation_split=(0.7, 0.15, 0.15)
    )

    print(f"Pipeline status: {results['status']}")
    print(f"Processed {results['metrics']['symbol_count']} symbols")
    print(f"Total rows collected: {results['metrics']['total_raw_rows']}")

    # Check results
    if results['status'] == 'completed':
        print("✅ Pipeline completed successfully!")

    return results

# Run pipeline
results = asyncio.run(run_training_pipeline())
```

## Configuration

Environment variables for data pipeline:

```
DATA_STORAGE_PATH=/data/price_forecasting
MARKET_DATA_SERVICE_URL=http://localhost:8001
SENTIMENT_SERVICE_URL=http://localhost:8002
RAG_SERVICE_URL=http://localhost:8003
FEATURE_STORE_TYPE=parquet  # or 'redis', 'postgres'
```

## Monitoring & Observability

- **Logging**: Structured logs for data operations
- **Metrics**: Data volume, processing time, quality scores
- **Alerts**: Data collection failures, quality violations
- **Dashboards**: Data lineage, quality metrics, pipeline status
