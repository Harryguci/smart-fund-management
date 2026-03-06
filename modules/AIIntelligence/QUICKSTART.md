# Sentiment Analysis Service - Quick Start Guide

**Module**: AIIntelligence > SentimentAnalysisService  
**Date**: February 11, 2026  
**Status**: Ready to Begin Development

---

## Prerequisites

Before starting development, ensure you have:

✅ **Software Installed**:
- Python 3.11 or higher
- Docker Desktop
- PostgreSQL client (psql)
- Git
- VS Code or PyCharm

✅ **Knowledge Required**:
- Python async/await
- FastAPI basics
- PostgreSQL
- Docker
- Basic ML/NLP concepts

✅ **Infrastructure Running** (from InvestorManagement module):
- PostgreSQL (port 5432)
- RabbitMQ (port 5672, management: 15672)
- Redis (port 6379)

---

## Step 1: Create Project Structure

```bash
# Navigate to modules directory
cd c:\Users\Admin\source\repos\SmartFund\modules

# Create AIIntelligence module
mkdir AIIntelligence
cd AIIntelligence

# Create directory structure
mkdir -p services/SentimentAnalysisService
cd services/SentimentAnalysisService

# Initialize Git (if not already done)
git init
```

---

## Step 2: Initialize Python Project with Poetry

```bash
# Install Poetry (if not installed)
pip install poetry

# Initialize project
# Note: Python <3.15 required for torch/triton compatibility
poetry init --name sentiment-analysis-service --python ">=3.11,<3.15"

# Add core dependencies
poetry add fastapi uvicorn[standard] sqlalchemy alembic psycopg2-binary asyncpg
poetry add pydantic-settings python-multipart python-jose[cryptography]
poetry add transformers torch torchvision torchaudio
poetry add celery redis aio-pika  # RabbitMQ
poetry add httpx aiohttp  # HTTP clients
poetry add python-dotenv

# Add development dependencies
poetry add --group dev pytest pytest-asyncio pytest-cov
poetry add --group dev black isort flake8 mypy
poetry add --group dev pre-commit

# Install dependencies
poetry install
```

---

## Step 3: Create FastAPI Application Structure

```bash
# Create app directory structure
mkdir -p app/{api/{v1/endpoints},core,models,schemas,services,ml,integrations,workers,db/{repositories,migrations},utils}

# Create __init__.py files
touch app/__init__.py
touch app/api/__init__.py
touch app/api/v1/__init__.py
touch app/api/v1/endpoints/__init__.py
touch app/core/__init__.py
touch app/models/__init__.py
touch app/schemas/__init__.py
touch app/services/__init__.py
touch app/ml/__init__.py
touch app/integrations/__init__.py
touch app/workers/__init__.py
touch app/db/__init__.py
touch app/db/repositories/__init__.py
touch app/utils/__init__.py

# Create tests directory
mkdir -p tests/{unit,integration,fixtures}
touch tests/__init__.py
```

### Windows (PowerShell)

```powershell
# Create app directory structure
$dirs = @(
  "app/api/v1/endpoints",
  "app/core",
  "app/models",
  "app/schemas",
  "app/services",
  "app/ml",
  "app/integrations",
  "app/workers",
  "app/db/repositories",
  "app/db/migrations",
  "app/utils",
  "tests/unit",
  "tests/integration",
  "tests/fixtures"
)
$dirs | ForEach-Object { New-Item -ItemType Directory -Force -Path $_ | Out-Null }

# Create __init__.py files
$initFiles = @(
  "app/__init__.py",
  "app/api/__init__.py",
  "app/api/v1/__init__.py",
  "app/api/v1/endpoints/__init__.py",
  "app/core/__init__.py",
  "app/models/__init__.py",
  "app/schemas/__init__.py",
  "app/services/__init__.py",
  "app/ml/__init__.py",
  "app/integrations/__init__.py",
  "app/workers/__init__.py",
  "app/db/__init__.py",
  "app/db/repositories/__init__.py",
  "app/utils/__init__.py",
  "tests/__init__.py"
)
$initFiles | ForEach-Object { New-Item -ItemType File -Force -Path $_ | Out-Null }
```

---

## Step 4: Create Core Configuration Files

### 4.1 Environment Variables (`.env`)

```bash
# Create .env file
cat > .env << 'EOF'
# Application
APP_NAME=SentimentAnalysisService
APP_VERSION=1.0.0
ENVIRONMENT=development
DEBUG=true
LOG_LEVEL=INFO

# Server
HOST=0.0.0.0
PORT=8000
WORKERS=4

# Database
DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_sentiment_analysis
DATABASE_POOL_SIZE=20
DATABASE_MAX_OVERFLOW=0

# Redis
REDIS_URL=redis://localhost:6379/0
CACHE_TTL=3600

# RabbitMQ
RABBITMQ_URL=amqp://sfms:changeme_rabbit@localhost:5672/sfms
RABBITMQ_EXCHANGE=SFMS.AIIntelligence

# JWT Authentication
JWT_ALGORITHM=RS256
JWT_AUDIENCE=SFMS.ApiGateway
AUTH_SERVER_URL=https://localhost:44301

# External APIs
ALPHA_VANTAGE_API_KEY=your_key_here
NEWSAPI_KEY=your_key_here

# ML Model
MODEL_NAME=ProsusAI/finbert
MODEL_DEVICE=cpu
BATCH_SIZE=16

# Celery
CELERY_BROKER_URL=redis://localhost:6379/1
CELERY_RESULT_BACKEND=redis://localhost:6379/2
EOF
```

### Windows (PowerShell)

```powershell
# Create .env file
@'
# Application
APP_NAME=SentimentAnalysisService
APP_VERSION=1.0.0
ENVIRONMENT=development
DEBUG=true
LOG_LEVEL=INFO

# Server
HOST=0.0.0.0
PORT=8000
WORKERS=4

# Database
DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_sentiment_analysis
DATABASE_POOL_SIZE=20
DATABASE_MAX_OVERFLOW=0

# Redis
REDIS_URL=redis://localhost:6379/0
CACHE_TTL=3600

# RabbitMQ
RABBITMQ_URL=amqp://sfms:changeme_rabbit@localhost:5672/sfms
RABBITMQ_EXCHANGE=SFMS.AIIntelligence

# JWT Authentication
JWT_ALGORITHM=RS256
JWT_AUDIENCE=SFMS.ApiGateway
AUTH_SERVER_URL=https://localhost:44301

# External APIs
ALPHA_VANTAGE_API_KEY=your_key_here
NEWSAPI_KEY=your_key_here

# ML Model
MODEL_NAME=ProsusAI/finbert
MODEL_DEVICE=cpu
BATCH_SIZE=16

# Celery
CELERY_BROKER_URL=redis://localhost:6379/1
CELERY_RESULT_BACKEND=redis://localhost:6379/2
'@ | Set-Content -Path ".env" -Encoding utf8
```

### 4.2 Configuration Settings (`app/core/config.py`)

```python
# app/core/config.py

from pydantic_settings import BaseSettings, SettingsConfigDict

class Settings(BaseSettings):
    """Application settings."""

    model_config = SettingsConfigDict(env_file=".env", case_sensitive=True)
    
    # Application
    APP_NAME: str = "SentimentAnalysisService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"
    
    # Server
    HOST: str = "0.0.0.0"
    PORT: int = 8000
    WORKERS: int = 4
    
    # Database
    DATABASE_URL: str
    DATABASE_POOL_SIZE: int = 20
    DATABASE_MAX_OVERFLOW: int = 0
    
    # Redis
    REDIS_URL: str
    CACHE_TTL: int = 3600
    
    # RabbitMQ
    RABBITMQ_URL: str
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"
    
    # JWT
    JWT_ALGORITHM: str = "RS256"
    JWT_AUDIENCE: str = "SFMS.ApiGateway"
    AUTH_SERVER_URL: str
    
    # External APIs
    ALPHA_VANTAGE_API_KEY: str
    NEWSAPI_KEY: str
    
    # ML Model
    MODEL_NAME: str = "ProsusAI/finbert"
    MODEL_DEVICE: str = "cpu"
    BATCH_SIZE: int = 16
    
    # Celery
    CELERY_BROKER_URL: str
    CELERY_RESULT_BACKEND: str

settings = Settings()
```

### 4.3 Main Application (`app/main.py`)

```python
# app/main.py

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from contextlib import asynccontextmanager
import logging

from app.core.config import settings
from app.api.v1.router import api_router
from app.db.session import engine, Base

# Configure logging
logging.basicConfig(
    level=settings.LOG_LEVEL,
    format="%(asctime)s - %(name)s - %(levelname)s - %(message)s"
)
logger = logging.getLogger(__name__)

@asynccontextmanager
async def lifespan(app: FastAPI):
    """Startup and shutdown events."""
    logger.info(f"Starting {settings.APP_NAME} v{settings.APP_VERSION}")
    
    # Create database tables
    async with engine.begin() as conn:
        await conn.run_sync(Base.metadata.create_all)
    
    logger.info("Database tables created")
    
    yield
    
    logger.info("Shutting down...")

# Create FastAPI application
app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="Sentiment Analysis Service for SmartFund Management System",
    lifespan=lifespan
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["http://localhost:3000"],  # Frontend URL
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Include API router
app.include_router(api_router, prefix="/api/v1")

# Health check endpoint
@app.get("/health")
async def health_check():
    """Health check endpoint."""
    return {
        "status": "healthy",
        "service": settings.APP_NAME,
        "version": settings.APP_VERSION
    }

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(
        "app.main:app",
        host=settings.HOST,
        port=settings.PORT,
        reload=settings.DEBUG,
        workers=1 if settings.DEBUG else settings.WORKERS
    )
```

### Windows (PowerShell): create Step 4 files

Run this from the folder that contains your `app/` directory (for example `...\services\SentimentAnalysisService\` or `...\modules\AIIntelligence\`).

```powershell
# app/core/config.py
New-Item -ItemType Directory -Force -Path "app/core" | Out-Null
@'
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=".env", case_sensitive=True)

    # Application
    APP_NAME: str = "SentimentAnalysisService"
    APP_VERSION: str = "1.0.0"
    ENVIRONMENT: str = "development"
    DEBUG: bool = True
    LOG_LEVEL: str = "INFO"

    # Server
    HOST: str = "0.0.0.0"
    PORT: int = 8000
    WORKERS: int = 4

    # Database
    DATABASE_URL: str
    DATABASE_POOL_SIZE: int = 20
    DATABASE_MAX_OVERFLOW: int = 0

    # Redis
    REDIS_URL: str
    CACHE_TTL: int = 3600

    # RabbitMQ
    RABBITMQ_URL: str
    RABBITMQ_EXCHANGE: str = "SFMS.AIIntelligence"

    # JWT
    JWT_ALGORITHM: str = "RS256"
    JWT_AUDIENCE: str = "SFMS.ApiGateway"
    AUTH_SERVER_URL: str

    # External APIs
    ALPHA_VANTAGE_API_KEY: str
    NEWSAPI_KEY: str

    # ML Model
    MODEL_NAME: str = "ProsusAI/finbert"
    MODEL_DEVICE: str = "cpu"
    BATCH_SIZE: int = 16

    # Celery
    CELERY_BROKER_URL: str
    CELERY_RESULT_BACKEND: str


settings = Settings()
'@ | Set-Content -Path "app/core/config.py" -Encoding utf8

# app/main.py
@'
from contextlib import asynccontextmanager
import logging

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from app.core.config import settings
from app.api.v1.router import api_router
from app.db.session import engine, Base


logging.basicConfig(
    level=settings.LOG_LEVEL,
    format="%(asctime)s - %(name)s - %(levelname)s - %(message)s",
)
logger = logging.getLogger(__name__)


@asynccontextmanager
async def lifespan(app: FastAPI):
    logger.info(f"Starting {settings.APP_NAME} v{settings.APP_VERSION}")

    async with engine.begin() as conn:
        await conn.run_sync(Base.metadata.create_all)

    logger.info("Database tables created")
    yield
    logger.info("Shutting down...")


app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="Sentiment Analysis Service for SmartFund Management System",
    lifespan=lifespan,
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["http://localhost:3000"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(api_router, prefix="/api/v1")


@app.get("/health")
async def health_check():
    return {"status": "healthy", "service": settings.APP_NAME, "version": settings.APP_VERSION}


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(
        "app.main:app",
        host=settings.HOST,
        port=settings.PORT,
        reload=settings.DEBUG,
        workers=1 if settings.DEBUG else settings.WORKERS,
    )
'@ | Set-Content -Path "app/main.py" -Encoding utf8
```

---

## Step 5: Set Up Database

### 5.1 Database Session (`app/db/session.py`)

```python
# app/db/session.py

from sqlalchemy.ext.asyncio import create_async_engine, AsyncSession, async_sessionmaker
from sqlalchemy.orm import declarative_base

from app.core.config import settings

# Create async engine
engine = create_async_engine(
    settings.DATABASE_URL.replace("postgresql://", "postgresql+asyncpg://"),
    pool_size=settings.DATABASE_POOL_SIZE,
    max_overflow=settings.DATABASE_MAX_OVERFLOW,
    echo=settings.DEBUG
)

# Create session factory
AsyncSessionLocal = async_sessionmaker(
    engine,
    class_=AsyncSession,
    expire_on_commit=False
)

# Base class for models
Base = declarative_base()

# Dependency to get DB session
async def get_db():
    async with AsyncSessionLocal() as session:
        try:
            yield session
        finally:
            await session.close()
```

### 5.2 Initialize Database

```bash
# Create database
docker exec -it sfms-postgres psql -U sfms -d postgres -c "CREATE DATABASE sfms_sentiment_analysis;"

# Verify
docker exec -it sfms-postgres psql -U sfms -d sfms_sentiment_analysis -c "SELECT version();"
```

### Windows (PowerShell)

```powershell
# Create database (connect to maintenance DB `postgres`)
docker exec -it sfms-postgres psql -U sfms -d postgres -c "CREATE DATABASE sfms_sentiment_analysis;"

# Verify
docker exec -it sfms-postgres psql -U sfms -d sfms_sentiment_analysis -c "SELECT version();"
```

---

## Step 6: Create First Model and API Endpoint

### 6.1 Pydantic Schema (`app/schemas/sentiment.py`)

```python
# app/schemas/sentiment.py

from pydantic import BaseModel, Field
from typing import Literal
from datetime import datetime

class SentimentScore(BaseModel):
    """Sentiment score response."""
    sentiment: Literal["bullish", "bearish", "neutral"]
    confidence: float = Field(..., ge=0.0, le=1.0)
    bullish_score: float = Field(..., ge=0.0, le=1.0)
    bearish_score: float = Field(..., ge=0.0, le=1.0)
    neutral_score: float = Field(..., ge=0.0, le=1.0)

class SentimentResult(SentimentScore):
    """Extended sentiment result with metadata."""
    ticker: str
    article_count: int
    analyzed_at: datetime
    cache_hit: bool = False
```

### 6.2 API Endpoint (`app/api/v1/endpoints/sentiment.py`)

```python
# app/api/v1/endpoints/sentiment.py

from fastapi import APIRouter, HTTPException
from app.schemas.sentiment import SentimentScore

router = APIRouter()

@router.post("/analyze-text", response_model=SentimentScore)
async def analyze_text(text: str):
    """
    Analyze sentiment of arbitrary text.
    
    This is a placeholder - we'll implement the actual logic later.
    """
    if not text or len(text.strip()) == 0:
        raise HTTPException(status_code=400, detail="Text cannot be empty")
    
    # TODO: Implement actual sentiment analysis with FinBERT
    return SentimentScore(
        sentiment="neutral",
        confidence=0.5,
        bullish_score=0.33,
        bearish_score=0.33,
        neutral_score=0.34
    )
```

### 6.3 API Router (`app/api/v1/router.py`)

```python
# app/api/v1/router.py

from fastapi import APIRouter
from app.api.v1.endpoints import sentiment

api_router = APIRouter()

api_router.include_router(
    sentiment.router,
    prefix="/sentiment",
    tags=["sentiment"]
)
```

---

## Step 7: Run the Application

```bash
# Activate poetry shell
poetry shell

# Run FastAPI server
python -m app.main

# Or use uvicorn directly
uvicorn app.main:app --reload --host 0.0.0.0 --port 8000
```

**Test the API**:
```bash
# Health check
curl http://localhost:8000/health

# API docs
open http://localhost:8000/docs

# Test sentiment endpoint
curl -X POST "http://localhost:8000/api/v1/sentiment/analyze-text?text=Apple%20stock%20is%20soaring%20today"
```

---

## Step 8: Set Up Docker

### 8.1 Dockerfile

```dockerfile
# Dockerfile

FROM python:3.11-slim

WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    gcc \
    postgresql-client \
    && rm -rf /var/lib/apt/lists/*

# Install Poetry
RUN pip install poetry

# Copy dependency files
COPY pyproject.toml poetry.lock ./

# Install Python dependencies
RUN poetry config virtualenvs.create false \
    && poetry install --no-interaction --no-ansi --no-root --no-dev

# Copy application code
COPY app ./app
COPY alembic.ini ./

# Expose port
EXPOSE 8000

# Run application
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
```

### 8.2 Docker Compose

```yaml
# docker-compose.yml

version: '3.8'

services:
  sentiment-api:
    build: .
    ports:
      - "8000:8000"
    environment:
      - DATABASE_URL=postgresql://sfms:changeme_postgres@postgres:5432/sfms_sentiment_analysis
      - REDIS_URL=redis://redis:6379/0
      - RABBITMQ_URL=amqp://sfms:changeme_rabbit@rabbitmq:5672/sfms
    depends_on:
      - postgres
      - redis
      - rabbitmq
    volumes:
      - ./app:/app/app
    networks:
      - sfms-network

  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_USER: sfms
      POSTGRES_PASSWORD: changeme_postgres
      POSTGRES_DB: sfms_sentiment_analysis
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    networks:
      - sfms-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - sfms-network

  rabbitmq:
    image: rabbitmq:3-management-alpine
    environment:
      RABBITMQ_DEFAULT_USER: sfms
      RABBITMQ_DEFAULT_PASS: changeme_rabbit
      RABBITMQ_DEFAULT_VHOST: sfms
    ports:
      - "5672:5672"
      - "15672:15672"
    networks:
      - sfms-network

volumes:
  postgres_data:

networks:
  sfms-network:
    driver: bridge
```

### 8.3 Run with Docker

```bash
# Build and start services
docker-compose up -d

# View logs
docker-compose logs -f sentiment-api

# Stop services
docker-compose down
```

---

## Step 9: Download and Test FinBERT Model

### 9.1 Create Model Wrapper (`app/ml/finbert_model.py`)

```python
# app/ml/finbert_model.py

from transformers import AutoTokenizer, AutoModelForSequenceClassification
import torch
from typing import Dict
import logging

logger = logging.getLogger(__name__)

class FinBERTModel:
    """Wrapper for FinBERT sentiment analysis model."""
    
    def __init__(self, model_name: str = "ProsusAI/finbert", device: str = "cpu"):
        logger.info(f"Loading FinBERT model: {model_name}")
        
        self.tokenizer = AutoTokenizer.from_pretrained(model_name)
        self.model = AutoModelForSequenceClassification.from_pretrained(model_name)
        self.device = torch.device(device)
        self.model.to(self.device)
        self.model.eval()
        
        logger.info(f"FinBERT model loaded successfully on device: {self.device}")
    
    def predict(self, text: str) -> Dict[str, float]:
        """
        Predict sentiment for given text.
        
        Args:
            text: Input text to analyze
        
        Returns:
            Dictionary with sentiment scores
        """
        # Tokenize
        inputs = self.tokenizer(
            text,
            return_tensors="pt",
            truncation=True,
            max_length=512,
            padding=True
        ).to(self.device)
        
        # Predict
        with torch.no_grad():
            outputs = self.model(**inputs)
            predictions = torch.nn.functional.softmax(outputs.logits, dim=-1)
        
        # Extract probabilities
        probs = predictions[0].cpu().numpy()
        
        return {
            "bullish": float(probs[0]),
            "bearish": float(probs[1]),
            "neutral": float(probs[2])
        }

# Global model instance (loaded once at startup)
_model = None

def get_model() -> FinBERTModel:
    """Get or create FinBERT model instance."""
    global _model
    if _model is None:
        from app.core.config import settings
        _model = FinBERTModel(
            model_name=settings.MODEL_NAME,
            device=settings.MODEL_DEVICE
        )
    return _model
```

### 9.2 Test Model

```python
# test_model.py

from app.ml.finbert_model import FinBERTModel

def test_finbert():
    model = FinBERTModel()
    
    # Test cases
    texts = [
        "Apple reports record earnings, stock soars 10%",
        "Tesla faces major recall, investors concerned",
        "Market remains stable with no significant changes"
    ]
    
    for text in texts:
        scores = model.predict(text)
        sentiment = max(scores, key=scores.get)
        print(f"\nText: {text}")
        print(f"Sentiment: {sentiment}")
        print(f"Scores: {scores}")

if __name__ == "__main__":
    test_finbert()
```

**Run test**:
```bash
python test_model.py
```

---

## Step 10: Next Steps

### Immediate Tasks

1. ✅ **Complete API Endpoints**
   - Implement `/sentiment/ticker/{ticker}`
   - Implement `/sentiment/batch`
   - Add authentication

2. ✅ **Create Database Models**
   - `news_articles` table
   - `sentiment_results` table
   - Alembic migrations

3. ✅ **Integrate News APIs**
   - Alpha Vantage client
   - NewsAPI client
   - News collector service

4. ✅ **Add Celery Workers**
   - Background sentiment analysis
   - Scheduled news collection

5. ✅ **Write Tests**
   - Unit tests for services
   - Integration tests for APIs

### Learning Resources

**FastAPI**:
- Official Docs: https://fastapi.tiangolo.com/
- Tutorial: https://fastapi.tiangolo.com/tutorial/

**SQLAlchemy (Async)**:
- Docs: https://docs.sqlalchemy.org/en/20/orm/extensions/asyncio.html

**Transformers (Hugging Face)**:
- Docs: https://huggingface.co/docs/transformers/
- FinBERT Model: https://huggingface.co/ProsusAI/finbert

**Celery**:
- Docs: https://docs.celeryq.dev/

---

## Troubleshooting

### Issue: Model Download Fails

```bash
# Manually download model
python -c "from transformers import AutoTokenizer, AutoModelForSequenceClassification; AutoTokenizer.from_pretrained('ProsusAI/finbert'); AutoModelForSequenceClassification.from_pretrained('ProsusAI/finbert')"
```

### Issue: Database Connection Error

```bash
# Check PostgreSQL is running
docker ps | grep postgres

# Test connection
psql -h localhost -U sfms -d sfms_sentiment_analysis
```

### Issue: RabbitMQ Connection Error

```bash
# Check RabbitMQ is running
docker ps | grep rabbitmq

# Access management UI
open http://localhost:15672
# Login: sfms / changeme_rabbit
```

---

## Development Workflow

```bash
# 1. Create feature branch
git checkout -b feature/implement-sentiment-endpoint

# 2. Make changes
# ... code ...

# 3. Run tests
poetry run pytest

# 4. Format code
poetry run black app/
poetry run isort app/

# 5. Run linter
poetry run flake8 app/

# 6. Commit changes
git add .
git commit -m "feat: implement sentiment endpoint"

# 7. Push and create PR
git push origin feature/implement-sentiment-endpoint
```

---

## Getting Help

**Documentation**:
- Architecture: `docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md`
- Service Development Guide: `.claude/rules/SERVICE_DEVELOPMENT_GUIDE.md`

**Team**:
- Ask questions in team chat
- Review existing InvestorManagement services for patterns

**External Resources**:
- FastAPI Discord: https://discord.gg/fastapi
- Hugging Face Forum: https://discuss.huggingface.co/

---

**Ready to start coding! 🚀**

Next: Implement Phase 1 tasks from architecture document.
