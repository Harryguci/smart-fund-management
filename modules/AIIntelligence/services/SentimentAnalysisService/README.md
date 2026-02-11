# SentimentAnalysisService

**Sentiment Analysis Service for SmartFund Management System - AI Intelligence Module**

## Overview

This service analyzes market sentiment derived from financial news using FinBERT, a BERT-based model fine-tuned for financial text analysis. It provides REST API endpoints for real-time sentiment analysis of financial news texts.

## Features

✅ **Sentiment Analysis**: Analyze financial news texts with bullish/bearish/neutral classification  
✅ **FinBERT Model**: Industry-standard financial sentiment analysis model  
✅ **REST API**: FastAPI endpoints with automatic OpenAPI documentation  
✅ **High Performance**: Async processing with efficient model loading  
✅ **Comprehensive Logging**: Structured logging for debugging and monitoring

## Technology Stack

- **Python**: 3.11+
- **Framework**: FastAPI
- **ML Model**: FinBERT (Hugging Face Transformers)
- **Deep Learning**: PyTorch
- **Validation**: Pydantic v2

## Quick Start

### Prerequisites

- Python 3.11 or higher
- Poetry (Python package manager)

### Installation

```bash
# Clone the repository (if not already cloned)
cd modules/AIIntelligence/services/SentimentAnalysisService

# Install dependencies with Poetry
poetry install

# Create .env file from template
cp .env.example .env
```

### Running the Service

```bash
# Activate Poetry shell
poetry shell

# Run the FastAPI server
python -m app.main

# Or use uvicorn directly
uvicorn app.main:app --reload --host 0.0.0.0 --port 8000
```

The service will be available at: `http://localhost:8000`

## API Documentation

### Interactive API Docs

Once the service is running, visit:

- **Swagger UI**: http://localhost:8000/docs
- **ReDoc**: http://localhost:8000/redoc

### Endpoints

#### POST /api/v1/sentiment/analyze-text

Analyze sentiment of financial text.

**Request**:

```json
{
  "text": "Apple reports strong quarterly earnings, stock soars 10%"
}
```

**Response**:

```json
{
  "sentiment": "bullish",
  "confidence": 0.85,
  "bullish_score": 0.85,
  "bearish_score": 0.1,
  "neutral_score": 0.05
}
```

#### GET /health

Check service health status.

**Response**:

```json
{
  "status": "healthy",
  "service": "SentimentAnalysisService",
  "version": "1.0.0",
  "model_loaded": true,
  "timestamp": "2026-02-11T09:30:00Z"
}
```

## Testing

```bash
# Run all tests
poetry run pytest

# Run with coverage
poetry run pytest --cov=app --cov-report=html

# Run specific test file
poetry run pytest tests/unit/test_finbert_model.py -v
```

## Development

### Code Formatting

```bash
# Format code with Black
poetry run black app/

# Sort imports with isort
poetry run isort app/

# Run linter
poetry run flake8 app/
```

### Project Structure

```
SentimentAnalysisService/
├── app/
│   ├── api/v1/          # API endpoints
│   ├── core/            # Configuration
│   ├── ml/              # FinBERT model
│   ├── schemas/         # Pydantic models
│   ├── services/        # Business logic
│   └── main.py          # FastAPI app
├── tests/               # Test suite
├── pyproject.toml       # Dependencies
├── .env.example         # Environment template
└── README.md            # This file
```

## Configuration

Environment variables can be set in `.env` file:

```bash
# Application
APP_NAME=SentimentAnalysisService
DEBUG=true
LOG_LEVEL=INFO

# Server
HOST=0.0.0.0
PORT=8000

# ML Model
MODEL_NAME=ProsusAI/finbert
MODEL_DEVICE=cpu  # or "cuda" for GPU
```

## Model Information

**FinBERT Model**: `ProsusAI/finbert`

- Pre-trained on 4.9B financial tokens
- 85%+ accuracy on financial sentiment tasks
- Model size: ~440MB (downloaded on first run)
- Inference time: ~200ms per article (CPU)

## Troubleshooting

### Model Download Fails

The FinBERT model will be automatically downloaded from Hugging Face on first run. If download fails:

```bash
# Manually download model
python -c "from transformers import AutoTokenizer, AutoModelForSequenceClassification; AutoTokenizer.from_pretrained('ProsusAI/finbert'); AutoModelForSequenceClassification.from_pretrained('ProsusAI/finbert')"
```

### Port Already in Use

Change the port in `.env`:

```bash
PORT=8001
```

## Contributing

1. Create a feature branch
2. Make your changes
3. Run tests: `poetry run pytest`
4. Format code: `poetry run black app/`
5. Commit and create PR

## License

Proprietary - SmartFund Management System

## Documentation

- **Architecture**: `../../docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md`
- **Quick Start Guide**: `../../QUICKSTART.md`
- **Module README**: `../../README.md`

## Support

For issues or questions, refer to the comprehensive documentation or contact the SmartFund development team.

---

**Version**: 1.0.0  
**Status**: ✅ Core Implementation Complete  
**Last Updated**: February 11, 2026
