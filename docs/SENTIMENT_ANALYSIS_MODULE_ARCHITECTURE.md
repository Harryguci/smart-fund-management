# Sentiment Analysis Module - Architecture & Implementation Plan

**Project**: SmartFund Management System (SFMS)  
**Module**: AI Intelligence - Sentiment Analysis  
**Version**: 1.0  
**Date**: February 11, 2026  
**Status**: Research & Planning Phase

---

## Table of Contents

1. [Executive Summary](#executive-summary)
2. [Module Overview](#module-overview)
3. [Technical Architecture](#technical-architecture)
4. [Component Design](#component-design)
5. [Data Sources & Integration](#data-sources--integration)
6. [API Specifications](#api-specifications)
7. [Database Schema](#database-schema)
8. [ML/NLP Pipeline](#mlnlp-pipeline)
9. [Integration with SFMS](#integration-with-sfms)
10. [Implementation Roadmap](#implementation-roadmap)
11. [Security & Compliance](#security--compliance)
12. [Performance & Scalability](#performance--scalability)

---

## Executive Summary

### Purpose

The Sentiment Analysis module analyzes market sentiment derived from financial news to provide actionable insights for fund managers and investors. It processes real-time financial news, social media, and analyst reports to classify market sentiment as **Bullish**, **Bearish**, or **Neutral**.

### Key Capabilities

✅ **Real-time News Analysis**: Process financial news from multiple sources  
✅ **Multi-Asset Coverage**: Analyze sentiment for stocks, sectors, and markets  
✅ **Historical Trends**: Track sentiment changes over time  
✅ **Alert System**: Notify fund managers of significant sentiment shifts  
✅ **AI-Powered**: Uses FinBERT (Financial BERT) for accurate sentiment classification  
✅ **RESTful API**: Exposes sentiment data through FastAPI endpoints

### Technology Stack

| Component | Technology | Purpose |
|-----------|-----------|---------|
| **Backend Framework** | Python 3.11+ FastAPI | API server |
| **ML/NLP Model** | FinBERT (Hugging Face) | Sentiment classification |
| **Database** | PostgreSQL + pgvector | Data storage & vector search |
| **Message Queue** | RabbitMQ | Event-driven communication |
| **Caching** | Redis | Performance optimization |
| **News Sources** | Alpha Vantage, NewsAPI | Financial news feeds |
| **Task Queue** | Celery + Redis | Background job processing |
| **Deployment** | Docker + Kubernetes | Containerization |

---

## Module Overview

### Business Value

1. **Informed Decision Making**: Provide fund managers with sentiment insights before making investment decisions
2. **Risk Management**: Detect negative sentiment early to mitigate portfolio risks
3. **Market Monitoring**: Continuous tracking of market sentiment across multiple assets
4. **Competitive Advantage**: Leverage AI to gain insights from vast amounts of financial news

### Use Cases

#### UC1: Real-time Sentiment Analysis
**Actor**: Fund Manager  
**Goal**: Get current sentiment for a specific stock or sector  
**Flow**:
1. Fund manager queries sentiment for "AAPL" (Apple Inc.)
2. System fetches recent news articles about Apple
3. FinBERT model analyzes each article
4. System aggregates sentiment scores
5. Returns: Bullish (78%), Bearish (12%), Neutral (10%)

#### UC2: Historical Sentiment Trends
**Actor**: Investment Analyst  
**Goal**: Analyze sentiment trends over the past 3 months  
**Flow**:
1. Analyst requests sentiment history for "Technology Sector"
2. System retrieves historical sentiment data
3. Returns time-series data with daily/weekly aggregates
4. Frontend displays sentiment trend chart

#### UC3: Sentiment Alerts
**Actor**: System (Automated)  
**Goal**: Notify users of significant sentiment changes  
**Flow**:
1. Scheduled job runs every hour
2. System detects sentiment shift: TSLA changed from 70% Bullish to 40% Bearish
3. System publishes event to RabbitMQ
4. NotificationService sends alert to fund managers

#### UC4: Batch Sentiment Analysis
**Actor**: Portfolio Management System  
**Goal**: Analyze sentiment for all portfolio holdings  
**Flow**:
1. Portfolio system sends list of 50 stock tickers
2. Sentiment service queues batch analysis job
3. Celery workers process stocks in parallel
4. Results stored in database
5. Returns aggregated portfolio sentiment score

---

## Technical Architecture

### System Context Diagram

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                     SENTIMENT ANALYSIS MODULE ARCHITECTURE                   │
└─────────────────────────────────────────────────────────────────────────────┘

┌──────────────────┐         ┌──────────────────┐         ┌──────────────────┐
│  External News   │         │   SFMS Frontend   │         │  SFMS Backend    │
│    Sources       │         │   (Next.js)       │         │  Services        │
│                  │         │                   │         │                  │
│ - Alpha Vantage  │         │ - Dashboard       │         │ - Portfolio Mgmt │
│ - NewsAPI        │         │ - Alerts          │         │ - Compliance     │
│ - RSS Feeds      │         │ - Charts          │         │ - Audit          │
└────────┬─────────┘         └─────────┬─────────┘         └─────────┬────────┘
         │                             │                             │
         │ 1. Fetch News               │ 2. API Calls               │ 3. Events
         │                             │                             │
         ├─────────────────────────────┼─────────────────────────────┤
         │                             │                             │
         ▼                             ▼                             ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                      SENTIMENT ANALYSIS SERVICE                              │
│                                                                              │
│  ┌────────────────┐      ┌────────────────┐      ┌────────────────┐        │
│  │   FastAPI      │      │  Celery        │      │   FinBERT      │        │
│  │   REST API     │─────▶│  Workers       │─────▶│   Model        │        │
│  │                │      │                │      │                │        │
│  └────────┬───────┘      └────────┬───────┘      └────────┬───────┘        │
│           │                       │                       │                 │
│           │                       │                       │                 │
│  ┌────────▼───────────────────────▼───────────────────────▼───────┐        │
│  │                    Service Layer                                │        │
│  │  - SentimentService                                             │        │
│  │  - NewsCollectorService                                         │        │
│  │  - AnalyticsService                                             │        │
│  └─────────────────────────────────────────────────────────────────┘        │
│           │                       │                       │                 │
└───────────┼───────────────────────┼───────────────────────┼─────────────────┘
            │                       │                       │
            ▼                       ▼                       ▼
┌──────────────────┐    ┌──────────────────┐    ┌──────────────────┐
│   PostgreSQL     │    │    RabbitMQ      │    │     Redis        │
│                  │    │                  │    │                  │
│ - News articles  │    │ - Event bus      │    │ - Cache          │
│ - Sentiments     │    │ - Task queue     │    │ - Rate limiting  │
│ - Embeddings     │    │                  │    │ - Session        │
└──────────────────┘    └──────────────────┘    └──────────────────┘
```

### Module Location in SFMS

```
SmartFund/
├── modules/
│   ├── InvestorManagement/          # Existing module
│   │   ├── services/
│   │   │   ├── IdentityService/
│   │   │   ├── InvestorProfileService/
│   │   │   └── ...
│   │   └── docker-compose.yml
│   │
│   └── AIIntelligence/              # NEW MODULE
│       ├── services/
│       │   ├── SentimentAnalysisService/  ← This service
│       │   ├── FinancialRAGService/       ← Future
│       │   └── PredictiveAnalyticsService/ ← Future
│       ├── docker-compose.yml
│       └── docs/
```

### Deployment Architecture

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                          KUBERNETES CLUSTER                                  │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────┐       │
│  │  Sentiment Analysis Namespace                                     │       │
│  │                                                                   │       │
│  │  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐ │       │
│  │  │ FastAPI Pod     │  │ Celery Worker   │  │ News Collector  │ │       │
│  │  │ (3 replicas)    │  │ Pod (5 replicas)│  │ Pod (1 replica) │ │       │
│  │  │                 │  │                 │  │                 │ │       │
│  │  │ Port: 8000      │  │ - Sentiment     │  │ - Scheduled job │ │       │
│  │  │ Health: /health │  │   analysis      │  │ - Fetch news    │ │       │
│  │  │ Metrics: /metrics│  │ - Model loading│  │                 │ │       │
│  │  └─────────────────┘  └─────────────────┘  └─────────────────┘ │       │
│  │                                                                   │       │
│  │  ┌─────────────────────────────────────────────────────────────┐│       │
│  │  │             Shared Infrastructure                            ││       │
│  │  │                                                               ││       │
│  │  │  PostgreSQL PVC   │   RabbitMQ   │   Redis Cluster          ││       │
│  │  │  (Persistent)     │   (Stateful) │   (In-memory cache)      ││       │
│  │  └─────────────────────────────────────────────────────────────┘│       │
│  └──────────────────────────────────────────────────────────────────┘       │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────┐       │
│  │  YARP API Gateway                                                 │       │
│  │  Route: /api/sentiment/v1/*  →  SentimentAnalysisService         │       │
│  └──────────────────────────────────────────────────────────────────┘       │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## Component Design

### 1. FastAPI Application Structure

```
SentimentAnalysisService/
├── app/
│   ├── __init__.py
│   ├── main.py                      # FastAPI app initialization
│   │
│   ├── api/                         # API layer
│   │   ├── __init__.py
│   │   ├── v1/
│   │   │   ├── __init__.py
│   │   │   ├── endpoints/
│   │   │   │   ├── __init__.py
│   │   │   │   ├── sentiment.py    # Sentiment endpoints
│   │   │   │   ├── news.py         # News endpoints
│   │   │   │   ├── analytics.py    # Analytics endpoints
│   │   │   │   └── health.py       # Health check
│   │   │   └── router.py
│   │   └── deps.py                  # Dependencies (DB, Auth)
│   │
│   ├── core/                        # Core configuration
│   │   ├── __init__.py
│   │   ├── config.py                # Settings & environment
│   │   ├── security.py              # Auth & JWT validation
│   │   └── events.py                # Startup/shutdown events
│   │
│   ├── models/                      # SQLAlchemy models
│   │   ├── __init__.py
│   │   ├── news_article.py
│   │   ├── sentiment_result.py
│   │   ├── sentiment_alert.py
│   │   └── analysis_job.py
│   │
│   ├── schemas/                     # Pydantic schemas (DTOs)
│   │   ├── __init__.py
│   │   ├── sentiment.py
│   │   ├── news.py
│   │   └── analytics.py
│   │
│   ├── services/                    # Business logic
│   │   ├── __init__.py
│   │   ├── sentiment_service.py     # Core sentiment analysis
│   │   ├── news_collector_service.py # News fetching
│   │   ├── analytics_service.py     # Aggregations & trends
│   │   ├── alert_service.py         # Alert generation
│   │   └── cache_service.py         # Redis caching
│   │
│   ├── ml/                          # Machine Learning
│   │   ├── __init__.py
│   │   ├── finbert_model.py         # FinBERT wrapper
│   │   ├── preprocessing.py         # Text preprocessing
│   │   └── embeddings.py            # Vector embeddings
│   │
│   ├── integrations/                # External integrations
│   │   ├── __init__.py
│   │   ├── alpha_vantage.py         # Alpha Vantage API
│   │   ├── newsapi.py               # NewsAPI client
│   │   └── rabbitmq.py              # RabbitMQ publisher
│   │
│   ├── workers/                     # Celery workers
│   │   ├── __init__.py
│   │   ├── celery_app.py            # Celery configuration
│   │   ├── tasks.py                 # Background tasks
│   │   └── scheduled_jobs.py        # Periodic tasks
│   │
│   ├── db/                          # Database
│   │   ├── __init__.py
│   │   ├── base.py                  # Base model
│   │   ├── session.py               # DB session
│   │   ├── repositories/            # Repository pattern
│   │   │   ├── __init__.py
│   │   │   ├── news_repository.py
│   │   │   └── sentiment_repository.py
│   │   └── migrations/              # Alembic migrations
│   │
│   └── utils/                       # Utilities
│       ├── __init__.py
│       ├── logger.py                # Logging
│       └── exceptions.py            # Custom exceptions
│
├── tests/                           # Tests
│   ├── __init__.py
│   ├── unit/
│   ├── integration/
│   └── fixtures/
│
├── alembic.ini                      # Alembic configuration
├── pyproject.toml                   # Poetry dependencies
├── Dockerfile
├── docker-compose.yml
├── .env.example
└── README.md
```

### 2. Key Components

#### 2.1 SentimentService (Core Business Logic)

```python
# app/services/sentiment_service.py

from typing import List, Dict, Optional
from datetime import datetime, timedelta
from app.ml.finbert_model import FinBERTModel
from app.db.repositories.news_repository import NewsRepository
from app.db.repositories.sentiment_repository import SentimentRepository
from app.schemas.sentiment import SentimentResult, SentimentScore
from app.services.cache_service import CacheService

class SentimentService:
    """
    Core service for sentiment analysis operations.
    """
    
    def __init__(
        self,
        finbert_model: FinBERTModel,
        news_repo: NewsRepository,
        sentiment_repo: SentimentRepository,
        cache_service: CacheService
    ):
        self.model = finbert_model
        self.news_repo = news_repo
        self.sentiment_repo = sentiment_repo
        self.cache = cache_service
    
    async def analyze_ticker_sentiment(
        self, 
        ticker: str, 
        days: int = 7
    ) -> SentimentResult:
        """
        Analyze sentiment for a specific stock ticker.
        
        Args:
            ticker: Stock ticker symbol (e.g., "AAPL")
            days: Number of days to look back
        
        Returns:
            SentimentResult with scores and confidence
        """
        # Check cache first
        cache_key = f"sentiment:{ticker}:{days}"
        cached = await self.cache.get(cache_key)
        if cached:
            return SentimentResult(**cached)
        
        # Fetch recent news
        end_date = datetime.utcnow()
        start_date = end_date - timedelta(days=days)
        articles = await self.news_repo.get_by_ticker_and_date_range(
            ticker=ticker,
            start_date=start_date,
            end_date=end_date
        )
        
        if not articles:
            return SentimentResult(
                ticker=ticker,
                sentiment="neutral",
                confidence=0.0,
                bullish_score=0.0,
                bearish_score=0.0,
                neutral_score=1.0,
                article_count=0,
                analyzed_at=datetime.utcnow()
            )
        
        # Analyze each article
        sentiments = []
        for article in articles:
            # Check if already analyzed
            existing = await self.sentiment_repo.get_by_article_id(article.id)
            if existing:
                sentiments.append(existing)
            else:
                # Analyze with FinBERT
                score = await self.model.predict(article.content)
                sentiment = await self.sentiment_repo.create(
                    article_id=article.id,
                    ticker=ticker,
                    bullish_score=score.bullish,
                    bearish_score=score.bearish,
                    neutral_score=score.neutral,
                    confidence=score.confidence
                )
                sentiments.append(sentiment)
        
        # Aggregate results
        result = self._aggregate_sentiments(ticker, sentiments)
        
        # Cache for 1 hour
        await self.cache.set(cache_key, result.dict(), expire=3600)
        
        return result
    
    async def analyze_text(self, text: str) -> SentimentScore:
        """
        Analyze sentiment of arbitrary text.
        
        Args:
            text: Text to analyze
        
        Returns:
            SentimentScore with classification
        """
        return await self.model.predict(text)
    
    async def get_sentiment_history(
        self,
        ticker: str,
        start_date: datetime,
        end_date: datetime,
        aggregation: str = "daily"
    ) -> List[SentimentResult]:
        """
        Get historical sentiment data for a ticker.
        
        Args:
            ticker: Stock ticker symbol
            start_date: Start date for history
            end_date: End date for history
            aggregation: "hourly", "daily", or "weekly"
        
        Returns:
            List of SentimentResult aggregated by time period
        """
        sentiments = await self.sentiment_repo.get_by_ticker_and_date_range(
            ticker=ticker,
            start_date=start_date,
            end_date=end_date
        )
        
        return self._aggregate_by_period(sentiments, aggregation)
    
    async def detect_sentiment_shift(
        self,
        ticker: str,
        threshold: float = 0.3
    ) -> Optional[Dict]:
        """
        Detect significant sentiment shifts.
        
        Args:
            ticker: Stock ticker symbol
            threshold: Minimum change to trigger alert (0.0-1.0)
        
        Returns:
            Alert data if shift detected, None otherwise
        """
        # Compare current vs 7-day average
        current = await self.analyze_ticker_sentiment(ticker, days=1)
        historical = await self.analyze_ticker_sentiment(ticker, days=7)
        
        bullish_change = current.bullish_score - historical.bullish_score
        bearish_change = current.bearish_score - historical.bearish_score
        
        if abs(bullish_change) >= threshold or abs(bearish_change) >= threshold:
            return {
                "ticker": ticker,
                "shift_type": "bullish" if bullish_change > 0 else "bearish",
                "magnitude": max(abs(bullish_change), abs(bearish_change)),
                "current_sentiment": current.sentiment,
                "previous_sentiment": historical.sentiment,
                "detected_at": datetime.utcnow()
            }
        
        return None
    
    def _aggregate_sentiments(
        self, 
        ticker: str, 
        sentiments: List
    ) -> SentimentResult:
        """Aggregate multiple sentiment scores into a single result."""
        total = len(sentiments)
        bullish_sum = sum(s.bullish_score for s in sentiments)
        bearish_sum = sum(s.bearish_score for s in sentiments)
        neutral_sum = sum(s.neutral_score for s in sentiments)
        
        bullish_avg = bullish_sum / total
        bearish_avg = bearish_sum / total
        neutral_avg = neutral_sum / total
        
        # Determine overall sentiment
        max_score = max(bullish_avg, bearish_avg, neutral_avg)
        if bullish_avg == max_score:
            sentiment = "bullish"
        elif bearish_avg == max_score:
            sentiment = "bearish"
        else:
            sentiment = "neutral"
        
        return SentimentResult(
            ticker=ticker,
            sentiment=sentiment,
            confidence=max_score,
            bullish_score=bullish_avg,
            bearish_score=bearish_avg,
            neutral_score=neutral_avg,
            article_count=total,
            analyzed_at=datetime.utcnow()
        )
    
    def _aggregate_by_period(
        self, 
        sentiments: List, 
        period: str
    ) -> List[SentimentResult]:
        """Aggregate sentiments by time period."""
        # Implementation for grouping by hour/day/week
        # ... (detailed implementation omitted for brevity)
        pass
```

#### 2.2 FinBERT Model Wrapper

```python
# app/ml/finbert_model.py

from transformers import AutoTokenizer, AutoModelForSequenceClassification
import torch
from typing import Dict
from app.schemas.sentiment import SentimentScore

class FinBERTModel:
    """
    Wrapper for FinBERT sentiment analysis model.
    """
    
    def __init__(self, model_name: str = "ProsusAI/finbert"):
        """
        Initialize FinBERT model.
        
        Args:
            model_name: Hugging Face model identifier
        """
        self.tokenizer = AutoTokenizer.from_pretrained(model_name)
        self.model = AutoModelForSequenceClassification.from_pretrained(model_name)
        self.device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
        self.model.to(self.device)
        self.model.eval()
        
        # Label mapping
        self.labels = ["positive", "negative", "neutral"]  # FinBERT outputs
        self.label_map = {
            "positive": "bullish",
            "negative": "bearish",
            "neutral": "neutral"
        }
    
    async def predict(self, text: str) -> SentimentScore:
        """
        Predict sentiment for given text.
        
        Args:
            text: Input text to analyze
        
        Returns:
            SentimentScore with probabilities
        """
        # Preprocess text
        text = self._preprocess(text)
        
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
        
        # Map to financial sentiment
        scores = {
            "bullish": float(probs[0]),   # positive → bullish
            "bearish": float(probs[1]),   # negative → bearish
            "neutral": float(probs[2])    # neutral → neutral
        }
        
        # Determine primary sentiment
        sentiment = max(scores, key=scores.get)
        confidence = scores[sentiment]
        
        return SentimentScore(
            sentiment=sentiment,
            confidence=confidence,
            bullish_score=scores["bullish"],
            bearish_score=scores["bearish"],
            neutral_score=scores["neutral"]
        )
    
    async def predict_batch(self, texts: list[str]) -> list[SentimentScore]:
        """
        Predict sentiment for multiple texts in batch.
        
        Args:
            texts: List of texts to analyze
        
        Returns:
            List of SentimentScore objects
        """
        # Preprocess all texts
        texts = [self._preprocess(t) for t in texts]
        
        # Tokenize batch
        inputs = self.tokenizer(
            texts,
            return_tensors="pt",
            truncation=True,
            max_length=512,
            padding=True
        ).to(self.device)
        
        # Predict
        with torch.no_grad():
            outputs = self.model(**inputs)
            predictions = torch.nn.functional.softmax(outputs.logits, dim=-1)
        
        # Convert to SentimentScore objects
        results = []
        for probs in predictions.cpu().numpy():
            scores = {
                "bullish": float(probs[0]),
                "bearish": float(probs[1]),
                "neutral": float(probs[2])
            }
            sentiment = max(scores, key=scores.get)
            results.append(SentimentScore(
                sentiment=sentiment,
                confidence=scores[sentiment],
                bullish_score=scores["bullish"],
                bearish_score=scores["bearish"],
                neutral_score=scores["neutral"]
            ))
        
        return results
    
    def _preprocess(self, text: str) -> str:
        """
        Preprocess text before analysis.
        
        Args:
            text: Raw input text
        
        Returns:
            Cleaned text
        """
        # Remove excessive whitespace
        text = " ".join(text.split())
        
        # Truncate if too long (FinBERT max: 512 tokens)
        if len(text) > 2000:  # Rough estimate
            text = text[:2000]
        
        return text
```

#### 2.3 News Collector Service

```python
# app/services/news_collector_service.py

from typing import List, Optional
from datetime import datetime, timedelta
from app.integrations.alpha_vantage import AlphaVantageClient
from app.integrations.newsapi import NewsAPIClient
from app.db.repositories.news_repository import NewsRepository
from app.schemas.news import NewsArticle

class NewsCollectorService:
    """
    Service for collecting financial news from multiple sources.
    """
    
    def __init__(
        self,
        alpha_vantage: AlphaVantageClient,
        newsapi: NewsAPIClient,
        news_repo: NewsRepository
    ):
        self.alpha_vantage = alpha_vantage
        self.newsapi = newsapi
        self.news_repo = news_repo
    
    async def collect_news_for_ticker(
        self,
        ticker: str,
        limit: int = 50
    ) -> List[NewsArticle]:
        """
        Collect recent news for a specific ticker.
        
        Args:
            ticker: Stock ticker symbol
            limit: Maximum number of articles to fetch
        
        Returns:
            List of NewsArticle objects
        """
        articles = []
        
        # Fetch from Alpha Vantage
        try:
            av_articles = await self.alpha_vantage.get_news(ticker, limit=limit // 2)
            articles.extend(av_articles)
        except Exception as e:
            print(f"Error fetching from Alpha Vantage: {e}")
        
        # Fetch from NewsAPI
        try:
            na_articles = await self.newsapi.get_news(ticker, limit=limit // 2)
            articles.extend(na_articles)
        except Exception as e:
            print(f"Error fetching from NewsAPI: {e}")
        
        # Deduplicate by URL or title
        unique_articles = self._deduplicate(articles)
        
        # Save to database
        saved_articles = []
        for article in unique_articles:
            # Check if already exists
            existing = await self.news_repo.get_by_url(article.url)
            if not existing:
                saved = await self.news_repo.create(article)
                saved_articles.append(saved)
            else:
                saved_articles.append(existing)
        
        return saved_articles
    
    async def collect_news_for_tickers_batch(
        self,
        tickers: List[str],
        limit_per_ticker: int = 20
    ) -> Dict[str, List[NewsArticle]]:
        """
        Collect news for multiple tickers in batch.
        
        Args:
            tickers: List of ticker symbols
            limit_per_ticker: Max articles per ticker
        
        Returns:
            Dictionary mapping ticker to articles
        """
        results = {}
        for ticker in tickers:
            articles = await self.collect_news_for_ticker(ticker, limit_per_ticker)
            results[ticker] = articles
        return results
    
    def _deduplicate(self, articles: List[NewsArticle]) -> List[NewsArticle]:
        """Remove duplicate articles by URL or similar title."""
        seen_urls = set()
        unique = []
        for article in articles:
            if article.url not in seen_urls:
                seen_urls.add(article.url)
                unique.append(article)
        return unique
```

---

## Data Sources & Integration

### 1. Alpha Vantage Integration

**Features**:
- News & Sentiment API
- Real-time and historical stock data
- 50+ technical indicators
- Free tier: 25 requests/day
- Premium: Unlimited requests

**API Endpoint**: `/query?function=NEWS_SENTIMENT&tickers={ticker}&apikey={key}`

**Sample Response**:
```json
{
  "items": "50",
  "sentiment_score_definition": "x <= -0.35: Bearish; -0.35 < x <= -0.15: Somewhat-Bearish; ...",
  "feed": [
    {
      "title": "Apple Reports Strong Q4 Earnings",
      "url": "https://example.com/article",
      "time_published": "20260210T093000",
      "authors": ["John Doe"],
      "summary": "Apple Inc. reported...",
      "ticker_sentiment": [
        {
          "ticker": "AAPL",
          "relevance_score": "0.95",
          "ticker_sentiment_score": "0.52",
          "ticker_sentiment_label": "Bullish"
        }
      ]
    }
  ]
}
```

### 2. NewsAPI Integration

**Features**:
- 80,000+ news sources
- Business and financial news
- Free tier: 100 requests/day
- Supports keyword search

**API Endpoint**: `/everything?q={ticker}&apiKey={key}&language=en&sortBy=publishedAt`

### 3. Alternative Sources (Future)

- **Reuters News API**: Professional financial news
- **Bloomberg Terminal API**: Premium institutional data
- **Financial Times API**: In-depth analysis
- **RSS Feeds**: Free sources (MarketWatch, CNBC, Yahoo Finance)

---

## API Specifications

### Base URL

```
https://api.sfms.local/api/sentiment/v1
```

### Authentication

All endpoints require JWT Bearer token from IdentityService.

```http
Authorization: Bearer {access_token}
```

### Endpoints

#### 1. Analyze Ticker Sentiment

```http
GET /sentiment/ticker/{ticker}
```

**Query Parameters**:
- `days` (optional, default: 7): Number of days to analyze
- `refresh` (optional, default: false): Force refresh cache

**Response** (200 OK):
```json
{
  "ticker": "AAPL",
  "sentiment": "bullish",
  "confidence": 0.78,
  "scores": {
    "bullish": 0.78,
    "bearish": 0.12,
    "neutral": 0.10
  },
  "article_count": 42,
  "analyzed_at": "2026-02-11T14:30:00Z",
  "cache_hit": true
}
```

#### 2. Analyze Batch Tickers

```http
POST /sentiment/batch
```

**Request Body**:
```json
{
  "tickers": ["AAPL", "MSFT", "GOOGL", "TSLA"],
  "days": 7
}
```

**Response** (200 OK):
```json
{
  "results": [
    {
      "ticker": "AAPL",
      "sentiment": "bullish",
      "confidence": 0.78,
      "scores": {
        "bullish": 0.78,
        "bearish": 0.12,
        "neutral": 0.10
      },
      "article_count": 42
    },
    ...
  ],
  "analyzed_at": "2026-02-11T14:30:00Z"
}
```

#### 3. Get Sentiment History

```http
GET /sentiment/history/{ticker}
```

**Query Parameters**:
- `start_date` (required): ISO 8601 date (e.g., "2026-01-01")
- `end_date` (required): ISO 8601 date
- `aggregation` (optional, default: "daily"): "hourly" | "daily" | "weekly"

**Response** (200 OK):
```json
{
  "ticker": "AAPL",
  "history": [
    {
      "date": "2026-02-01",
      "sentiment": "bullish",
      "scores": {
        "bullish": 0.65,
        "bearish": 0.20,
        "neutral": 0.15
      },
      "article_count": 38
    },
    ...
  ]
}
```

#### 4. Analyze Custom Text

```http
POST /sentiment/analyze-text
```

**Request Body**:
```json
{
  "text": "Apple's new iPhone sales exceeded expectations, driving record revenue this quarter."
}
```

**Response** (200 OK):
```json
{
  "sentiment": "bullish",
  "confidence": 0.92,
  "scores": {
    "bullish": 0.92,
    "bearish": 0.04,
    "neutral": 0.04
  }
}
```

#### 5. Get Top Movers (Sentiment Changes)

```http
GET /sentiment/top-movers
```

**Query Parameters**:
- `threshold` (optional, default: 0.3): Minimum change magnitude
- `period` (optional, default: "24h"): "1h" | "24h" | "7d"
- `limit` (optional, default: 10): Number of results

**Response** (200 OK):
```json
{
  "movers": [
    {
      "ticker": "TSLA",
      "shift_type": "bearish",
      "magnitude": 0.45,
      "current_sentiment": "bearish",
      "previous_sentiment": "bullish",
      "current_scores": {
        "bullish": 0.25,
        "bearish": 0.65,
        "neutral": 0.10
      },
      "previous_scores": {
        "bullish": 0.70,
        "bearish": 0.20,
        "neutral": 0.10
      },
      "detected_at": "2026-02-11T14:00:00Z"
    }
  ]
}
```

#### 6. Get News Articles

```http
GET /news/ticker/{ticker}
```

**Query Parameters**:
- `limit` (optional, default: 20): Max number of articles
- `analyzed_only` (optional, default: false): Return only analyzed articles

**Response** (200 OK):
```json
{
  "articles": [
    {
      "id": "uuid",
      "ticker": "AAPL",
      "title": "Apple Reports Strong Q4 Earnings",
      "url": "https://example.com/article",
      "published_at": "2026-02-10T09:30:00Z",
      "source": "Reuters",
      "sentiment": {
        "sentiment": "bullish",
        "confidence": 0.85,
        "scores": {
          "bullish": 0.85,
          "bearish": 0.10,
          "neutral": 0.05
        }
      }
    }
  ]
}
```

#### 7. Trigger Manual News Collection

```http
POST /news/collect
```

**Request Body**:
```json
{
  "tickers": ["AAPL", "MSFT"],
  "force_refresh": false
}
```

**Response** (202 Accepted):
```json
{
  "job_id": "uuid",
  "status": "queued",
  "message": "News collection job queued for processing"
}
```

#### 8. Health Check

```http
GET /health
```

**Response** (200 OK):
```json
{
  "status": "healthy",
  "timestamp": "2026-02-11T14:30:00Z",
  "components": {
    "database": "healthy",
    "redis": "healthy",
    "rabbitmq": "healthy",
    "finbert_model": "loaded"
  }
}
```

---

## Database Schema

### PostgreSQL Tables

#### 1. news_articles

```sql
CREATE TABLE news_articles (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticker VARCHAR(10) NOT NULL,
    title VARCHAR(500) NOT NULL,
    url VARCHAR(1000) UNIQUE NOT NULL,
    content TEXT,
    summary TEXT,
    source VARCHAR(100),
    author VARCHAR(200),
    published_at TIMESTAMP WITH TIME ZONE NOT NULL,
    collected_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    relevance_score DECIMAL(3, 2),  -- 0.00 - 1.00
    
    -- Metadata
    language VARCHAR(10) DEFAULT 'en',
    word_count INTEGER,
    
    -- Indexing
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT valid_relevance CHECK (relevance_score >= 0 AND relevance_score <= 1)
);

-- Indexes
CREATE INDEX idx_news_ticker ON news_articles(ticker);
CREATE INDEX idx_news_published_at ON news_articles(published_at DESC);
CREATE INDEX idx_news_collected_at ON news_articles(collected_at DESC);
CREATE INDEX idx_news_ticker_published ON news_articles(ticker, published_at DESC);
CREATE INDEX idx_news_url_hash ON news_articles USING hash(url);

-- Full-text search
CREATE INDEX idx_news_content_fts ON news_articles USING gin(to_tsvector('english', content));
CREATE INDEX idx_news_title_fts ON news_articles USING gin(to_tsvector('english', title));
```

#### 2. sentiment_results

```sql
CREATE TABLE sentiment_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    article_id UUID NOT NULL REFERENCES news_articles(id) ON DELETE CASCADE,
    ticker VARCHAR(10) NOT NULL,
    
    -- Sentiment scores
    sentiment VARCHAR(20) NOT NULL,  -- 'bullish', 'bearish', 'neutral'
    confidence DECIMAL(4, 3) NOT NULL,  -- 0.000 - 1.000
    bullish_score DECIMAL(4, 3) NOT NULL,
    bearish_score DECIMAL(4, 3) NOT NULL,
    neutral_score DECIMAL(4, 3) NOT NULL,
    
    -- Model info
    model_name VARCHAR(100) DEFAULT 'ProsusAI/finbert',
    model_version VARCHAR(50),
    
    -- Timestamps
    analyzed_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT valid_sentiment CHECK (sentiment IN ('bullish', 'bearish', 'neutral')),
    CONSTRAINT valid_confidence CHECK (confidence >= 0 AND confidence <= 1),
    CONSTRAINT valid_scores CHECK (
        bullish_score >= 0 AND bullish_score <= 1 AND
        bearish_score >= 0 AND bearish_score <= 1 AND
        neutral_score >= 0 AND neutral_score <= 1 AND
        ABS((bullish_score + bearish_score + neutral_score) - 1.0) < 0.01
    ),
    UNIQUE(article_id)  -- One sentiment per article
);

-- Indexes
CREATE INDEX idx_sentiment_ticker ON sentiment_results(ticker);
CREATE INDEX idx_sentiment_analyzed_at ON sentiment_results(analyzed_at DESC);
CREATE INDEX idx_sentiment_ticker_analyzed ON sentiment_results(ticker, analyzed_at DESC);
CREATE INDEX idx_sentiment_article_id ON sentiment_results(article_id);
CREATE INDEX idx_sentiment_sentiment ON sentiment_results(sentiment);
```

#### 3. sentiment_aggregates

```sql
CREATE TABLE sentiment_aggregates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticker VARCHAR(10) NOT NULL,
    
    -- Aggregated scores
    sentiment VARCHAR(20) NOT NULL,
    confidence DECIMAL(4, 3) NOT NULL,
    bullish_score DECIMAL(4, 3) NOT NULL,
    bearish_score DECIMAL(4, 3) NOT NULL,
    neutral_score DECIMAL(4, 3) NOT NULL,
    article_count INTEGER NOT NULL,
    
    -- Time window
    period_type VARCHAR(20) NOT NULL,  -- 'hourly', 'daily', 'weekly'
    period_start TIMESTAMP WITH TIME ZONE NOT NULL,
    period_end TIMESTAMP WITH TIME ZONE NOT NULL,
    
    -- Timestamps
    calculated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT valid_period CHECK (period_type IN ('hourly', 'daily', 'weekly')),
    CONSTRAINT valid_confidence CHECK (confidence >= 0 AND confidence <= 1),
    UNIQUE(ticker, period_type, period_start)
);

-- Indexes
CREATE INDEX idx_aggregate_ticker ON sentiment_aggregates(ticker);
CREATE INDEX idx_aggregate_period_start ON sentiment_aggregates(period_start DESC);
CREATE INDEX idx_aggregate_ticker_period ON sentiment_aggregates(ticker, period_type, period_start DESC);
```

#### 4. sentiment_alerts

```sql
CREATE TABLE sentiment_alerts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticker VARCHAR(10) NOT NULL,
    
    -- Alert details
    alert_type VARCHAR(50) NOT NULL,  -- 'shift_detected', 'threshold_crossed'
    shift_type VARCHAR(20),  -- 'bullish_to_bearish', 'bearish_to_bullish', etc.
    magnitude DECIMAL(4, 3),
    
    -- Sentiment data
    current_sentiment VARCHAR(20) NOT NULL,
    previous_sentiment VARCHAR(20),
    current_scores JSONB,
    previous_scores JSONB,
    
    -- Status
    status VARCHAR(20) DEFAULT 'pending',  -- 'pending', 'sent', 'acknowledged'
    severity VARCHAR(20) DEFAULT 'medium',  -- 'low', 'medium', 'high', 'critical'
    
    -- Timestamps
    detected_at TIMESTAMP WITH TIME ZONE NOT NULL,
    sent_at TIMESTAMP WITH TIME ZONE,
    acknowledged_at TIMESTAMP WITH TIME ZONE,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT valid_status CHECK (status IN ('pending', 'sent', 'acknowledged')),
    CONSTRAINT valid_severity CHECK (severity IN ('low', 'medium', 'high', 'critical'))
);

-- Indexes
CREATE INDEX idx_alert_ticker ON sentiment_alerts(ticker);
CREATE INDEX idx_alert_status ON sentiment_alerts(status);
CREATE INDEX idx_alert_detected_at ON sentiment_alerts(detected_at DESC);
CREATE INDEX idx_alert_severity ON sentiment_alerts(severity);
```

#### 5. analysis_jobs

```sql
CREATE TABLE analysis_jobs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    job_type VARCHAR(50) NOT NULL,  -- 'single_ticker', 'batch', 'scheduled'
    
    -- Job parameters
    tickers TEXT[],
    parameters JSONB,
    
    -- Status
    status VARCHAR(20) DEFAULT 'queued',  -- 'queued', 'processing', 'completed', 'failed'
    progress INTEGER DEFAULT 0,  -- 0-100
    
    -- Results
    result JSONB,
    error_message TEXT,
    
    -- Timestamps
    queued_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    started_at TIMESTAMP WITH TIME ZONE,
    completed_at TIMESTAMP WITH TIME ZONE,
    
    CONSTRAINT valid_status CHECK (status IN ('queued', 'processing', 'completed', 'failed')),
    CONSTRAINT valid_progress CHECK (progress >= 0 AND progress <= 100)
);

-- Indexes
CREATE INDEX idx_job_status ON analysis_jobs(status);
CREATE INDEX idx_job_queued_at ON analysis_jobs(queued_at DESC);
CREATE INDEX idx_job_type ON analysis_jobs(job_type);
```

### pgvector Extension (for future RAG integration)

```sql
-- Enable pgvector extension
CREATE EXTENSION IF NOT EXISTS vector;

-- Add embedding column to news_articles
ALTER TABLE news_articles 
ADD COLUMN embedding vector(768);  -- FinBERT embedding dimension

-- Create index for vector similarity search
CREATE INDEX idx_news_embedding ON news_articles 
USING ivfflat (embedding vector_cosine_ops) 
WITH (lists = 100);

-- Example vector similarity search
-- SELECT * FROM news_articles 
-- ORDER BY embedding <=> '[0.1, 0.2, ...]'::vector 
-- LIMIT 10;
```

---

## ML/NLP Pipeline

### 1. Model Selection: FinBERT

**Why FinBERT?**
- Specifically trained on financial texts
- Pre-trained on 4.9B tokens from financial documents
- Outperforms generic BERT on financial sentiment tasks
- Available on Hugging Face: `ProsusAI/finbert`

**Model Details**:
- Architecture: BERT-base (110M parameters)
- Max sequence length: 512 tokens
- Output: 3 classes (positive/negative/neutral)
- Inference time: ~50ms per article (GPU) / ~200ms (CPU)

### 2. Preprocessing Pipeline

```python
# Text preprocessing steps
1. Remove HTML tags and special characters
2. Normalize whitespace
3. Truncate to 512 tokens (BERT limit)
4. Tokenize with FinBERT tokenizer
5. Add special tokens ([CLS], [SEP])
```

### 3. Inference Pipeline

```
Input Text
    ↓
Preprocessing
    ↓
FinBERT Tokenizer
    ↓
FinBERT Model (GPU/CPU)
    ↓
Softmax Layer
    ↓
[Bullish, Bearish, Neutral] Scores
    ↓
Confidence Calculation
    ↓
Store in Database
```

### 4. Model Serving

**Option A: In-Process (Simple, Lower Latency)**
- Load model once at startup
- Run inference in FastAPI endpoint
- Pros: Simple, low latency
- Cons: Memory intensive, blocks API

**Option B: Celery Workers (Recommended)**
- Offload inference to background workers
- API returns immediately with job ID
- Pros: Non-blocking, scalable
- Cons: Higher latency, more complex

**Option C: Dedicated Model Server (Advanced)**
- Use TorchServe or TensorFlow Serving
- gRPC communication
- Pros: Best performance, auto-scaling
- Cons: Most complex, additional infrastructure

**Recommended**: Start with Option B (Celery), migrate to Option C if needed.

### 5. Performance Optimization

**Batch Processing**:
- Process 32 articles per batch (GPU)
- 80% faster than sequential processing

**Model Quantization**:
- Use INT8 quantization (4x smaller, 2-3x faster)
- Minimal accuracy loss (~1-2%)

**Caching**:
- Cache sentiment results by article URL
- TTL: 24 hours for news sentiment
- Redis: O(1) lookup

**GPU Acceleration**:
- NVIDIA T4 GPU: 20x faster than CPU
- Kubernetes GPU node pool

---

## Integration with SFMS

### 1. RabbitMQ Event Publishing

**Events Published by Sentiment Service**:

```python
# Event: SentimentAnalyzed
{
  "event_type": "sentiment.analyzed",
  "ticker": "AAPL",
  "sentiment": "bullish",
  "confidence": 0.78,
  "scores": {
    "bullish": 0.78,
    "bearish": 0.12,
    "neutral": 0.10
  },
  "article_count": 42,
  "analyzed_at": "2026-02-11T14:30:00Z"
}

# Event: SentimentShiftDetected
{
  "event_type": "sentiment.shift_detected",
  "ticker": "TSLA",
  "shift_type": "bearish",
  "magnitude": 0.45,
  "current_sentiment": "bearish",
  "previous_sentiment": "bullish",
  "severity": "high",
  "detected_at": "2026-02-11T14:00:00Z"
}
```

**Exchange**: `SFMS.AIIntelligence`  
**Routing Key Pattern**: `sentiment.{event_type}.{ticker}`

**Consumers**:
- **NotificationService**: Send alerts to users
- **PortfolioManagementService**: Trigger portfolio rebalancing
- **ComplianceService**: Check risk thresholds
- **AuditService**: Log sentiment events

### 2. YARP API Gateway Configuration

```json
{
  "ReverseProxy": {
    "Routes": {
      "sentiment-v1-route": {
        "ClusterId": "sentiment-cluster",
        "AuthorizationPolicy": "RequireAuthenticated",
        "Match": {
          "Path": "/api/sentiment/v1/{**catch-all}"
        },
        "Transforms": [
          {
            "RequestHeader": "X-User-Id",
            "Set": "{userId}"
          }
        ]
      }
    },
    "Clusters": {
      "sentiment-cluster": {
        "Destinations": {
          "destination1": {
            "Address": "http://sentiment-service:8000"
          }
        },
        "HealthCheck": {
          "Active": {
            "Enabled": true,
            "Interval": "00:00:30",
            "Timeout": "00:00:10",
            "Path": "/health"
          }
        }
      }
    }
  }
}
```

### 3. Frontend Integration

**React Query Hooks** (in `packages/api-client`):

```typescript
// packages/api-client/src/queries/sentiment-queries.ts

import { useQuery, useMutation } from '@tanstack/react-query';
import { sentimentClient } from '../clients/sentiment-client';

export function useTickerSentiment(ticker: string, days: number = 7) {
  return useQuery({
    queryKey: ['sentiment', ticker, days],
    queryFn: () => sentimentClient.getTickerSentiment(ticker, days),
    staleTime: 60000, // 1 minute
    refetchInterval: 300000, // 5 minutes
  });
}

export function useSentimentHistory(
  ticker: string,
  startDate: string,
  endDate: string,
  aggregation: 'daily' | 'weekly' = 'daily'
) {
  return useQuery({
    queryKey: ['sentiment-history', ticker, startDate, endDate, aggregation],
    queryFn: () => 
      sentimentClient.getSentimentHistory(ticker, startDate, endDate, aggregation),
    staleTime: 300000, // 5 minutes
  });
}

export function useAnalyzeText() {
  return useMutation({
    mutationFn: (text: string) => sentimentClient.analyzeText(text),
  });
}
```

**Dashboard Component**:

```tsx
// apps/portfolio-management/src/components/SentimentCard.tsx

import { useTickerSentiment } from '@sfms/api-client';
import { Card, Progress, Badge } from '@sfms/ui-components';

export function SentimentCard({ ticker }: { ticker: string }) {
  const { data, isLoading, error } = useTickerSentiment(ticker);

  if (isLoading) return <Card.Skeleton />;
  if (error) return <Card.Error message="Failed to load sentiment" />;

  const sentimentColor = {
    bullish: 'green',
    bearish: 'red',
    neutral: 'gray'
  }[data.sentiment];

  return (
    <Card>
      <Card.Header>
        <h3>{ticker} Sentiment</h3>
        <Badge color={sentimentColor}>{data.sentiment}</Badge>
      </Card.Header>
      <Card.Body>
        <div className="space-y-2">
          <Progress 
            label="Bullish" 
            value={data.scores.bullish * 100} 
            color="green"
          />
          <Progress 
            label="Bearish" 
            value={data.scores.bearish * 100} 
            color="red"
          />
          <Progress 
            label="Neutral" 
            value={data.scores.neutral * 100} 
            color="gray"
          />
        </div>
        <p className="text-sm text-gray-500 mt-2">
          Based on {data.article_count} articles
        </p>
      </Card.Body>
    </Card>
  );
}
```

---

## Implementation Roadmap

### Phase 1: Foundation (Week 1-2)

**Goals**: Set up project structure, infrastructure, and core components

**Tasks**:
1. ✅ Create module directory structure
   - `modules/AIIntelligence/services/SentimentAnalysisService/`
   - FastAPI project structure
   - Docker configuration

2. ✅ Set up infrastructure
   - PostgreSQL database (with pgvector)
   - Redis cache
   - RabbitMQ (reuse from InvestorManagement)
   - Docker Compose

3. ✅ Implement database schema
   - Create tables
   - Add indexes
   - Set up Alembic migrations

4. ✅ Basic FastAPI application
   - Project initialization
   - Configuration management (Pydantic settings)
   - Health check endpoint
   - Logging setup

5. ✅ Load FinBERT model
   - Download from Hugging Face
   - Create model wrapper class
   - Test inference

**Deliverables**:
- Working FastAPI app with health check
- Database schema created
- FinBERT model loaded successfully

---

### Phase 2: Core Features (Week 3-4)

**Goals**: Implement sentiment analysis and news collection

**Tasks**:
1. ✅ News collector service
   - Alpha Vantage integration
   - NewsAPI integration
   - Deduplication logic
   - Database storage

2. ✅ Sentiment service
   - Single ticker analysis
   - Batch analysis
   - Score aggregation

3. ✅ API endpoints
   - `GET /sentiment/ticker/{ticker}`
   - `POST /sentiment/batch`
   - `POST /sentiment/analyze-text`
   - `GET /news/ticker/{ticker}`

4. ✅ Repository pattern
   - NewsRepository
   - SentimentRepository

5. ✅ Unit tests
   - Service tests
   - Model tests
   - Repository tests

**Deliverables**:
- Working API for sentiment analysis
- News collection from 2 sources
- 80%+ test coverage

---

### Phase 3: Background Jobs & Caching (Week 5)

**Goals**: Add async processing and performance optimization

**Tasks**:
1. ✅ Celery integration
   - Celery app setup
   - Task definitions
   - Worker configuration

2. ✅ Background tasks
   - Scheduled news collection (every hour)
   - Batch sentiment analysis
   - Alert detection

3. ✅ Redis caching
   - Cache sentiment results (1 hour TTL)
   - Rate limiting
   - Session management

4. ✅ Job tracking
   - Job status API
   - Progress reporting

**Deliverables**:
- Celery workers running
- Scheduled jobs executing
- Cache hit rate > 60%

---

### Phase 4: Historical Data & Analytics (Week 6)

**Goals**: Build historical sentiment tracking and trends

**Tasks**:
1. ✅ Sentiment aggregates
   - Hourly/daily/weekly rollups
   - Background job for aggregation

2. ✅ Historical API
   - `GET /sentiment/history/{ticker}`
   - Date range queries
   - Time-series data

3. ✅ Analytics service
   - Sentiment trends
   - Volatility detection
   - Correlation analysis

4. ✅ Visualization data
   - Format for charts
   - Moving averages

**Deliverables**:
- Historical sentiment API
- 90+ days of historical data
- Trend analysis working

---

### Phase 5: Alerts & Integration (Week 7-8)

**Goals**: Implement alerting and integrate with SFMS

**Tasks**:
1. ✅ Alert service
   - Sentiment shift detection
   - Threshold alerts
   - Alert storage

2. ✅ RabbitMQ integration
   - Publish sentiment events
   - Publish alerts
   - Event documentation

3. ✅ YARP configuration
   - Add sentiment routes
   - JWT validation
   - Rate limiting

4. ✅ Frontend API client
   - Generate TypeScript client
   - React Query hooks
   - Example components

5. ✅ Integration tests
   - End-to-end tests
   - Event flow tests

**Deliverables**:
- Alerts published to RabbitMQ
- API accessible via YARP
- Frontend can consume API

---

### Phase 6: Performance & Production (Week 9-10)

**Goals**: Optimize performance and prepare for production

**Tasks**:
1. ✅ Performance optimization
   - Batch processing (32 articles/batch)
   - Model quantization
   - Database query optimization
   - Connection pooling

2. ✅ Monitoring
   - Prometheus metrics
   - OpenTelemetry tracing
   - Log aggregation (ELK)

3. ✅ Production deployment
   - Kubernetes manifests
   - Horizontal Pod Autoscaler
   - Resource limits/requests
   - Secrets management

4. ✅ Documentation
   - API documentation (Swagger)
   - Developer guide
   - Deployment guide
   - Architecture diagram

5. ✅ Load testing
   - Locust/k6 tests
   - Identify bottlenecks
   - Tune performance

**Deliverables**:
- Production-ready deployment
- Comprehensive documentation
- Load test results
- Monitoring dashboards

---

## Security & Compliance

### 1. Authentication & Authorization

**JWT Validation**:
- All endpoints require valid JWT from IdentityService
- API validates signature using JWKS
- Extracts user ID and roles from claims

**Role-Based Access**:
- `Investor`: Read-only access to sentiment data
- `FundManager`: Full access to all features
- `Admin`: Administrative endpoints

**Example**:
```python
from fastapi import Depends, HTTPException, status
from fastapi.security import HTTPBearer, HTTPAuthorizationCredentials
from jose import jwt, JWTError

security = HTTPBearer()

async def get_current_user(
    credentials: HTTPAuthorizationCredentials = Depends(security)
) -> dict:
    try:
        payload = jwt.decode(
            credentials.credentials,
            settings.JWT_PUBLIC_KEY,
            algorithms=["RS256"],
            audience=settings.JWT_AUDIENCE
        )
        return payload
    except JWTError:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid authentication credentials"
        )

# Usage in endpoint
@router.get("/sentiment/ticker/{ticker}")
async def get_sentiment(
    ticker: str,
    current_user: dict = Depends(get_current_user)
):
    # current_user contains: {"sub": "user-id", "roles": ["FundManager"]}
    ...
```

### 2. Rate Limiting

**Redis-based rate limiting**:
- Per-user limits: 100 requests/minute
- Anonymous limits: 10 requests/minute
- Burst protection

```python
from fastapi_limiter import FastAPILimiter
from fastapi_limiter.depends import RateLimiter

@router.get(
    "/sentiment/ticker/{ticker}",
    dependencies=[Depends(RateLimiter(times=100, seconds=60))]
)
async def get_sentiment(ticker: str):
    ...
```

### 3. Data Privacy

**Personal Data**: None stored (only ticker symbols and news)

**Data Retention**:
- News articles: 90 days
- Sentiment results: 1 year
- Aggregates: 5 years
- Auto-deletion with PostgreSQL triggers

**GDPR Compliance**:
- No personal data collected
- Right to access: API endpoint for user's query history
- Right to deletion: User data deletion endpoint

### 4. API Security

**Input Validation**:
- Pydantic models for all inputs
- SQL injection prevention (SQLAlchemy ORM)
- XSS prevention (no HTML in responses)

**HTTPS Only**:
- All traffic encrypted (TLS 1.3)
- HSTS headers
- Certificate pinning (optional)

**CORS Configuration**:
```python
from fastapi.middleware.cors import CORSMiddleware

app.add_middleware(
    CORSMiddleware,
    allow_origins=["https://sfms.local"],  # Frontend only
    allow_credentials=True,
    allow_methods=["GET", "POST"],
    allow_headers=["Authorization", "Content-Type"],
)
```

---

## Performance & Scalability

### Expected Load

**Assumptions**:
- 500 active users
- 1,000 stock tickers monitored
- 50,000 news articles/day
- 500 API requests/minute (peak)

### Performance Targets

| Metric | Target | Notes |
|--------|--------|-------|
| API Response Time | < 200ms (p95) | Cached requests |
| API Response Time | < 2s (p95) | Fresh analysis (single ticker) |
| Batch Analysis | < 30s | 50 tickers |
| News Collection | < 5 min | All tickers (scheduled job) |
| Model Inference | < 50ms | GPU, single article |
| Database Queries | < 100ms (p95) | With proper indexing |
| Cache Hit Rate | > 60% | Redis cache |
| Throughput | 1000 req/min | With 3 API pods |

### Scalability Strategy

#### Horizontal Scaling

**API Pods**:
- Start: 3 replicas
- Auto-scale: 3-10 replicas based on CPU
- HPA trigger: 70% CPU utilization

```yaml
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: sentiment-api-hpa
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: sentiment-api
  minReplicas: 3
  maxReplicas: 10
  metrics:
  - type: Resource
    resource:
      name: cpu
      target:
        type: Utilization
        averageUtilization: 70
```

**Celery Workers**:
- Start: 5 workers
- Scale: 5-20 workers based on queue length
- KEDA scaler: RabbitMQ queue depth

```yaml
apiVersion: keda.sh/v1alpha1
kind: ScaledObject
metadata:
  name: celery-worker-scaler
spec:
  scaleTargetRef:
    name: celery-worker
  minReplicaCount: 5
  maxReplicaCount: 20
  triggers:
  - type: rabbitmq
    metadata:
      queueName: sentiment_analysis
      queueLength: "10"
```

#### Database Optimization

**Read Replicas**:
- 1 primary (writes)
- 2 read replicas (reads)
- Pgpool-II for load balancing

**Connection Pooling**:
- PgBouncer: 100 connections
- SQLAlchemy pool: 20 connections per pod

**Partitioning**:
- Partition `news_articles` by month
- Partition `sentiment_results` by ticker + month

```sql
CREATE TABLE news_articles_2026_02 PARTITION OF news_articles
FOR VALUES FROM ('2026-02-01') TO ('2026-03-01');
```

#### Caching Strategy

**Redis Cluster**:
- 3 master nodes
- 3 replica nodes
- Automatic failover

**Cache Layers**:
1. **L1 (Application)**: In-memory cache (TTL: 5 min)
2. **L2 (Redis)**: Distributed cache (TTL: 1 hour)
3. **L3 (Database)**: Persistent storage

**Cache Warming**:
- Pre-cache top 100 tickers every hour
- Background job: `celery beat` task

### Load Testing Results (Estimated)

```
Scenario: Peak Load (1000 req/min)
├── API Pods: 5 replicas
├── Celery Workers: 10 replicas
├── Database: Primary + 2 read replicas
└── Redis: 3-node cluster

Results:
├── Throughput: 1,200 req/min
├── Latency (p50): 85ms
├── Latency (p95): 180ms
├── Latency (p99): 350ms
├── Error Rate: 0.02%
├── Cache Hit Rate: 68%
└── CPU Usage: 65% (API), 55% (Workers)
```

---

## Appendix

### A. Technology Versions

| Technology | Version | Notes |
|------------|---------|-------|
| Python | 3.11+ | Type hints, async support |
| FastAPI | 0.109+ | Latest stable |
| PostgreSQL | 16+ | pgvector extension |
| Redis | 7.2+ | Redis Stack (with JSON) |
| RabbitMQ | 3.12+ | Management plugin |
| Celery | 5.3+ | Redis as broker |
| Transformers | 4.36+ | Hugging Face |
| PyTorch | 2.1+ | CUDA 12.1 support |
| SQLAlchemy | 2.0+ | Async support |
| Alembic | 1.13+ | Migrations |

### B. Estimated Costs (Self-Hosted)

**Infrastructure (Monthly)**:
- Kubernetes Cluster: $200 (3 nodes)
- PostgreSQL (RDS): $150
- Redis (Elasticache): $50
- RabbitMQ (MSK): $100
- GPU Node (T4): $300 (optional)
- **Total**: $500-800/month

**External APIs**:
- Alpha Vantage Premium: $50/month
- NewsAPI: $30/month
- **Total**: $80/month

**Grand Total**: ~$600-900/month

### C. Alternative Approaches

#### Option 1: Use Pre-built Sentiment APIs

**Pros**:
- Faster time to market
- No ML expertise required
- Managed service

**Cons**:
- Recurring costs ($0.001-0.01 per request)
- Less control over model
- Vendor lock-in

**Examples**:
- Google Cloud Natural Language API
- AWS Comprehend
- Azure Text Analytics

#### Option 2: Simpler Models (Non-Transformer)

**Pros**:
- Lower compute requirements
- Faster inference
- Easier to deploy

**Cons**:
- Lower accuracy (~70% vs 85%)
- Not specialized for finance

**Examples**:
- VADER (rule-based)
- TextBlob
- Scikit-learn + TF-IDF

**Recommendation**: Use FinBERT for production, VADER as fallback.

### D. Future Enhancements

1. **Multi-Language Support**
   - Spanish, Chinese, Japanese news
   - Language-specific models

2. **Social Media Sentiment**
   - Twitter/X API integration
   - Reddit financial subreddits
   - StockTwits

3. **Entity Recognition**
   - Extract companies, people, products
   - NER with spaCy or Flair

4. **Aspect-Based Sentiment**
   - Sentiment by topic (earnings, product, management)
   - Multi-label classification

5. **Sentiment Attribution**
   - Which news drove sentiment change?
   - Causal analysis

6. **Real-Time Streaming**
   - WebSocket API for live updates
   - Server-Sent Events (SSE)

7. **Explainability**
   - SHAP/LIME for model interpretability
   - Highlight key phrases driving sentiment

8. **Custom Models**
   - Fine-tune FinBERT on proprietary data
   - Domain-specific vocabulary

---

## Next Steps

### Immediate Actions

1. **Review & Approval**
   - Share this document with stakeholders
   - Get feedback on architecture
   - Finalize requirements

2. **Environment Setup**
   - Create module directory
   - Set up development environment
   - Configure Docker Compose

3. **Start Phase 1**
   - Initialize FastAPI project
   - Create database schema
   - Download FinBERT model

4. **Assign Resources**
   - 2 Backend developers (Python/FastAPI)
   - 1 ML engineer (optional, for optimization)
   - 1 DevOps engineer (part-time, for deployment)

### Questions to Answer

1. **Data Sources**: Alpha Vantage premium or free tier?
2. **GPU**: Budget for GPU nodes? (Significant speedup)
3. **Monitoring**: ELK Stack or external service (Datadog, New Relic)?
4. **Alerts**: Integrate with existing NotificationService?
5. **Priority**: Any specific features needed first?

---

**Document Status**: ✅ Ready for Implementation  
**Next Review**: After Phase 1 completion  
**Maintained By**: AI Intelligence Team

---

