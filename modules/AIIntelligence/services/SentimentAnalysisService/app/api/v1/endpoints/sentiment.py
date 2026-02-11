"""Sentiment analysis API endpoints."""

from fastapi import APIRouter, HTTPException, status
from app.schemas.sentiment import SentimentScore, AnalyzeTextRequest
from app.services.sentiment_service import SentimentService
from app.ml.finbert_model import get_model
import logging

logger = logging.getLogger(__name__)

router = APIRouter()


@router.post(
    "/analyze-text",
    response_model=SentimentScore,
    status_code=status.HTTP_200_OK,
    summary="Analyze text sentiment",
    description="Analyze the sentiment of financial news text using FinBERT model.",
)
async def analyze_text(request: AnalyzeTextRequest):
    """
    Analyze sentiment of arbitrary financial text.

    Args:
        request: Request containing text to analyze

    Returns:
        SentimentScore with classification and probabilities

    Raises:
        HTTPException: 400 if validation fails, 500 if processing error
    """
    try:
        logger.info(f"Received sentiment analysis request")

        # Get model instance
        model = get_model()

        # Create service
        service = SentimentService(finbert_model=model)

        # Analyze text
        result = await service.analyze_text(request.text)

        return result

    except ValueError as e:
        logger.error(f"Validation error: {e}")
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST, detail=str(e)
        )
    except Exception as e:
        logger.error(f"Unexpected error during sentiment analysis: {e}", exc_info=True)
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"Internal server error: {str(e)}",
        )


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
        model = get_model()
        return {"status": "healthy", "model_loaded": True}
    except Exception as e:
        return {"status": "unhealthy", "model_loaded": False, "error": str(e)}
