"""Sentiment analysis API endpoints."""

import logging
from datetime import datetime, timedelta
from typing import Optional

from fastapi import APIRouter, Depends, HTTPException, Query, status

from app.core.security import UserContext, get_current_user, require_finance_admin
from app.db.repositories.sentiment_aggregate_repository import SentimentAggregateRepository
from app.db.repositories.sentiment_repository import SentimentRepository
from app.db.session import get_db
from app.ml.finbert_model import get_model
from app.schemas.sentiment import (
    AnalyzeTextRequest,
    BatchAnalyzeTextRequest,
    BatchAnalyzeTextResult,
    SentimentScore,
    TickerHistoryPoint,
    TickerAggregateHistoryResponse,
    TickerAggregatePoint,
    TickerSentimentHistoryResponse,
    TickerSentimentResult,
    SentimentExplainResponse,
)
from app.services.sentiment_service import SentimentService
from app.services.sentiment_explain_service import SentimentExplainService
from app.utils.language_utils import normalize_language_code
from app.core.config import settings as app_settings
from app.utils import cache as cache_utils
import logging
from app.services.providers.provider_factory import NewsProviderFactory, ProviderType

logger = logging.getLogger(__name__)

router = APIRouter()
internal_router = APIRouter()
public_router = APIRouter()


def get_sentiment_service() -> SentimentService:
    """Dependency that provides a SentimentService instance."""
    model = get_model()
    return SentimentService(finbert_model=model)


@router.post(
    "/analyze-text",
    response_model=SentimentScore,
    status_code=status.HTTP_200_OK,
    summary="Analyze text sentiment",
    description="Analyze the sentiment of financial news text using the configured sentiment model.",
)
async def analyze_text(
    request: AnalyzeTextRequest,
    service: SentimentService = Depends(get_sentiment_service),
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    Analyze sentiment of arbitrary financial text.

    Returns a `SentimentScore` with the dominant sentiment label and
    per-class probabilities.
    """
    try:
        logger.info("Received single-text sentiment analysis request")
        return await service.analyze_text(request.text)
    except ValueError as e:
        logger.error("Validation error during analyze_text: %s", e)
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=str(e),
        ) from e
    except Exception as e:  # pragma: no cover - defensive logging
        logger.error(
            "Unexpected error during sentiment analysis: %s", e, exc_info=True
        )
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Internal server error while analyzing sentiment",
        ) from e


@router.post(
    "/batch",
    response_model=BatchAnalyzeTextResult,
    status_code=status.HTTP_200_OK,
    summary="Analyze sentiment for a batch of texts",
    description="Analyze sentiment for multiple financial texts in a single request.",
)
async def analyze_batch_text(
    request: BatchAnalyzeTextRequest,
    service: SentimentService = Depends(get_sentiment_service),
    current_user: UserContext = Depends(require_finance_admin),
):
    """
    Analyze sentiment for a batch of texts.

    Texts are processed sequentially in this initial implementation and
    the results are returned in the same order as the input list.
    """
    try:
        logger.info("Received batch sentiment analysis request (count=%s)", len(request.texts))
        results = await service.analyze_batch_text(request.texts)
        return BatchAnalyzeTextResult(results=results)
    except ValueError as e:
        logger.error("Validation error during analyze_batch_text: %s", e)
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=str(e),
        ) from e
    except Exception as e:  # pragma: no cover - defensive logging
        logger.error(
            "Unexpected error during batch sentiment analysis: %s", e, exc_info=True
        )
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Internal server error while analyzing batch sentiment",
        ) from e


@router.get(
    "/ticker/{ticker}",
    response_model=TickerSentimentResult,
    status_code=status.HTTP_200_OK,
    summary="Get aggregated sentiment for a ticker",
    description=(
        "Fetch recent news for the given ticker and compute an aggregated "
        "sentiment over a configurable time window."
    ),
)
async def get_ticker_sentiment(
    ticker: str,
    provider: Optional[str] = Query(
        default=None,
        description="Optional provider override (alpha_vantage, newsapi, custom_crawler)",
    ),
    lookback_hours: int = Query(
        default=24,
        ge=1,
        le=168,
        description="How many past hours of news to consider for aggregation",
    ),
    limit: int = Query(
        default=50,
        ge=1,
        le=200,
        description="Maximum number of articles to analyze",
    ),
    service: SentimentService = Depends(get_sentiment_service),
    current_user: UserContext = Depends(get_current_user),
):
    """
    Get aggregated sentiment for a given ticker symbol.

    This endpoint uses the configured news provider(s) to pull recent news
    and then applies the configured sentiment model to compute an average sentiment.
    """
    try:
        provider_instance = None
        if provider:
            raw = provider.strip().lower()
            mapping = {
                "etl_db": ProviderType.ETL_DB,
                "provider_system": ProviderType.PROVIDER_SYSTEM,
                "alpha_vantage": ProviderType.ALPHA_VANTAGE,
                "newsapi": ProviderType.NEWSAPI,
                "custom_crawler": ProviderType.CUSTOM_CRAWLER,
            }
            if raw in mapping:
                provider_instance = NewsProviderFactory.create_provider(mapping[raw])

        logger.info(
            "Received ticker sentiment request for %s (lookback=%sh, limit=%s, provider=%s)",
            ticker,
            lookback_hours,
            limit,
            provider,
        )
        return await service.analyze_ticker(
            ticker=ticker,
            lookback_hours=lookback_hours,
            limit=limit,
            provider=provider_instance,
        )
    except ValueError as e:
        logger.error("Ticker sentiment validation error: %s", e)
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=str(e),
        ) from e
    except KeyError as e:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"Unsupported provider: {provider}",
        ) from e
    except Exception as e:  # pragma: no cover - defensive logging
        logger.error(
            "Unexpected error during ticker sentiment analysis: %s",
            e,
            exc_info=True,
        )
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Internal server error while analyzing ticker sentiment",
        ) from e


@router.get(
    "/ticker/{ticker}/explain",
    response_model=SentimentExplainResponse,
    status_code=status.HTTP_200_OK,
    summary="Explain ticker sentiment with DeepSeek",
    description=(
        "Build a Markdown narrative that interprets the current FinBERT sentiment "
        "snapshot and recent headlines (Vietnamese by default)."
    ),
)
async def explain_ticker_sentiment(
    ticker: str,
    lookback_hours: int = Query(default=24, ge=1, le=168),
    limit: int = Query(default=50, ge=1, le=200),
    language: str = Query(default="vi", description="Response language: vi or en"),
    service: SentimentService = Depends(get_sentiment_service),
    current_user: UserContext = Depends(get_current_user),
):
    """Generate a DeepSeek explanation for the admin sentiment dashboard."""
    lang = normalize_language_code(
        language, default=app_settings.SENTIMENT_EXPLAIN_DEFAULT_LANGUAGE
    )
    try:
        snapshot = await service.analyze_ticker(
            ticker=ticker,
            lookback_hours=lookback_hours,
            limit=limit,
        )
        news_items = await service.get_news_with_sentiment(
            ticker=ticker,
            limit=min(limit, 8),
        )
        headline_lines = []
        for item in news_items:
            title = (item.get("title") or "").strip()
            if not title:
                continue
            source = item.get("source") or "news"
            sentiment_label = item.get("sentiment") or "neutral"
            headline_lines.append(f"- [{source}] ({sentiment_label}) {title}")

        explain_service = SentimentExplainService()
        explanation, model, provider = await explain_service.explain(
            snapshot,
            headline_lines,
            language=lang,
        )
        return SentimentExplainResponse(
            ticker=snapshot.ticker,
            explanation=explanation,
            model=model,
            provider=provider,
            language=lang,
        )
    except ValueError as e:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=str(e),
        ) from e
    except Exception as e:
        logger.error("Sentiment explain failed for %s: %s", ticker, e, exc_info=True)
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Failed to generate sentiment explanation",
        ) from e


@internal_router.get(
    "/ticker/{ticker}",
    response_model=TickerSentimentResult,
    status_code=status.HTTP_200_OK,
    summary="Internal ticker sentiment endpoint",
)
async def get_ticker_sentiment_internal(
    ticker: str,
    provider: Optional[str] = Query(
        default=None,
        description="Optional provider override (alpha_vantage, newsapi, custom_crawler)",
    ),
    lookback_hours: int = Query(
        default=24,
        ge=1,
        le=168,
        description="How many past hours of news to consider for aggregation",
    ),
    limit: int = Query(
        default=50,
        ge=1,
        le=200,
        description="Maximum number of articles to analyze",
    ),
    service: SentimentService = Depends(get_sentiment_service),
):
    """
    Internal service-to-service variant of ticker sentiment without user auth.
    """
    try:
        provider_instance = None
        if provider:
            raw = provider.strip().lower()
            mapping = {
                "etl_db": ProviderType.ETL_DB,
                "provider_system": ProviderType.PROVIDER_SYSTEM,
                "alpha_vantage": ProviderType.ALPHA_VANTAGE,
                "newsapi": ProviderType.NEWSAPI,
                "custom_crawler": ProviderType.CUSTOM_CRAWLER,
            }
            if raw in mapping:
                provider_instance = NewsProviderFactory.create_provider(mapping[raw])

        logger.info(
            "Received internal ticker sentiment request for %s (lookback=%sh, limit=%s, provider=%s)",
            ticker,
            lookback_hours,
            limit,
            provider,
        )
        return await service.analyze_ticker(
            ticker=ticker,
            lookback_hours=lookback_hours,
            limit=limit,
            provider=provider_instance,
        )
    except ValueError as e:
        logger.error("Internal ticker sentiment validation error: %s", e)
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=str(e),
        ) from e
    except KeyError as e:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"Unsupported provider: {provider}",
        ) from e
    except Exception as e:  # pragma: no cover - defensive logging
        logger.error(
            "Unexpected error during internal ticker sentiment analysis: %s",
            e,
            exc_info=True,
        )
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Internal server error while analyzing ticker sentiment",
        ) from e


@public_router.get(
    "/ticker/{ticker}",
    response_model=TickerSentimentResult,
    status_code=status.HTTP_200_OK,
    summary="Public ticker sentiment for landing page",
)
async def get_public_ticker_sentiment(
    ticker: str,
    lookback_hours: int = Query(
        default=24,
        ge=1,
        le=168,
        description="How many past hours of news to consider for aggregation",
    ),
    limit: int = Query(
        default=50,
        ge=1,
        le=200,
        description="Maximum number of articles to analyze",
    ),
    service: SentimentService = Depends(get_sentiment_service),
):
    """Anonymous guest sentiment snapshot (public landing)."""
    return await get_ticker_sentiment_internal(
        ticker=ticker,
        provider=None,
        lookback_hours=lookback_hours,
        limit=limit,
        service=service,
    )


@public_router.get(
    "/news/{ticker}",
    status_code=status.HTTP_200_OK,
    summary="Public news with sentiment for landing page",
)
async def get_public_ticker_news_with_sentiment(
    ticker: str,
    limit: int = Query(default=12, ge=1, le=50),
    service: SentimentService = Depends(get_sentiment_service),
):
    """Anonymous guest news feed with sentiment labels."""
    try:
        return await service.get_news_with_sentiment(ticker=ticker, limit=limit)
    except Exception as e:
        logger.error("Error fetching public news with sentiment: %s", e, exc_info=True)
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Error fetching news with sentiment",
        ) from e


@router.get(
    "/news/{ticker}",
    status_code=status.HTTP_200_OK,
    summary="Get news articles with sentiment for a ticker",
    description="Fetch recent news for the given ticker and return them with individual sentiment analysis.",
)
async def get_ticker_news_with_sentiment(
    ticker: str,
    limit: int = Query(default=20, ge=1, le=100),
    service: SentimentService = Depends(get_sentiment_service),
    current_user: UserContext = Depends(get_current_user),
):
    """
    Get a list of news articles for a given ticker symbol with sentiment.
    """
    try:
        return await service.get_news_with_sentiment(ticker=ticker, limit=limit)
    except Exception as e:
        logger.error("Error fetching news with sentiment: %s", e, exc_info=True)
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="Error fetching news with sentiment",
        ) from e


@router.get(
    "/history/{ticker}",
    response_model=TickerAggregateHistoryResponse,
    status_code=status.HTTP_200_OK,
    summary="Get aggregated sentiment history for a ticker",
    description=(
        "Return a time series of aggregated sentiment points for the given ticker, "
        "computed from pre-calculated sentiment aggregates."
    ),
)
async def get_ticker_history(
    ticker: str,
    period_type: str = Query(
        default="daily",
        description="Aggregation period type: hourly or daily",
        pattern="^(hourly|daily)$",
    ),
    days: int = Query(
        default=7,
        ge=1,
        le=90,
        description="Number of past days to include in the history window",
    ),
    service: SentimentService = Depends(get_sentiment_service),
    db=Depends(get_db),
    current_user: UserContext = Depends(get_current_user),
):
    """
    Get aggregated sentiment history for a ticker.
    """
    end_ts = datetime.utcnow()
    start_ts = end_ts - timedelta(days=days)
    logger.info(
        "Requested ticker sentiment history for %s from %s to %s (days=%s)",
        ticker,
        start_ts.isoformat(),
        end_ts.isoformat(),
        days,
    )

    cache_key = f"sentiment:history:{ticker.upper()}:{period_type}:{days}"
    cached = cache_utils.get_json(cache_key)
    if cached:
        return TickerAggregateHistoryResponse(**cached)

    agg_repo = SentimentAggregateRepository(session=db)
    aggregates = await agg_repo.get_aggregates_for_ticker(
        ticker=ticker,
        period_type=period_type,
        from_ts=start_ts,
        to_ts=end_ts,
    )

    points = [
        TickerAggregatePoint(
            timestamp=a.period_start,
            period_type=a.period_type,
            sentiment=a.sentiment,
            confidence=a.confidence,
            bullish_score=a.bullish_score,
            bearish_score=a.bearish_score,
            neutral_score=a.neutral_score,
            article_count=a.article_count,
        )
        for a in aggregates
    ]

    response = TickerAggregateHistoryResponse(
        ticker=ticker.upper(),
        period_type=period_type,
        points=points,
    )
    cache_utils.set_json(cache_key, response.model_dump(), ttl_seconds=60 * 30)
    return response


@internal_router.get(
    "/history/{ticker}",
    response_model=TickerAggregateHistoryResponse,
    status_code=status.HTTP_200_OK,
    summary="Internal ticker sentiment history endpoint",
)
async def get_ticker_history_internal(
    ticker: str,
    period_type: str = Query(
        default="daily",
        description="Aggregation period type: hourly or daily",
        pattern="^(hourly|daily)$",
    ),
    days: int = Query(
        default=7,
        ge=1,
        le=90,
        description="Number of past days to include in the history window",
    ),
    service: SentimentService = Depends(get_sentiment_service),
    db=Depends(get_db),
):
    """
    Internal service-to-service variant of sentiment history without user auth.
    """
    end_ts = datetime.utcnow()
    start_ts = end_ts - timedelta(days=days)
    logger.info(
        "Requested internal ticker sentiment history for %s from %s to %s (days=%s)",
        ticker,
        start_ts.isoformat(),
        end_ts.isoformat(),
        days,
    )

    cache_key = f"sentiment:history:{ticker.upper()}:{period_type}:{days}"
    cached = cache_utils.get_json(cache_key)
    if cached:
        return TickerAggregateHistoryResponse(**cached)

    agg_repo = SentimentAggregateRepository(session=db)
    aggregates = await agg_repo.get_aggregates_for_ticker(
        ticker=ticker,
        period_type=period_type,
        from_ts=start_ts,
        to_ts=end_ts,
    )

    points = [
        TickerAggregatePoint(
            timestamp=a.period_start,
            period_type=a.period_type,
            sentiment=a.sentiment,
            confidence=a.confidence,
            bullish_score=a.bullish_score,
            bearish_score=a.bearish_score,
            neutral_score=a.neutral_score,
            article_count=a.article_count,
        )
        for a in aggregates
    ]

    response = TickerAggregateHistoryResponse(
        ticker=ticker.upper(),
        period_type=period_type,
        points=points,
    )
    cache_utils.set_json(cache_key, response.model_dump(), ttl_seconds=60 * 30)
    return response


@router.get(
    "/history/raw/{ticker}",
    response_model=TickerSentimentHistoryResponse,
    status_code=status.HTTP_200_OK,
    summary="Get raw sentiment snapshot history for a ticker",
    description="Return raw sentiment snapshots (unaggregated) for debugging and advanced clients.",
)
async def get_ticker_history_raw(
    ticker: str,
    days: int = Query(default=7, ge=1, le=90),
    service: SentimentService = Depends(get_sentiment_service),
    db=Depends(get_db),
):
    end_ts = datetime.utcnow()
    start_ts = end_ts - timedelta(days=days)

    repo = SentimentRepository(session=db)
    points = await repo.get_ticker_history(ticker=ticker, from_ts=start_ts, to_ts=end_ts)
    return await service.get_ticker_history(ticker=ticker, points=points)


@router.get(
    "/health",
    summary="Health check for sentiment endpoint",
    description="Check if the sentiment analysis service is ready.",
)
async def sentiment_health():
    """
    Check sentiment service health.

    Returns:
        Health status
    """
    try:
        # Check if model is loaded
        get_model()
        return {"status": "healthy", "model_loaded": True}
    except Exception as e:  # pragma: no cover - defensive logging
        logger.error("Sentiment health check failed: %s", e)
        return {"status": "unhealthy", "model_loaded": False, "error": str(e)}
