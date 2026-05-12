"""FinBERT model wrapper for sentiment analysis."""

from __future__ import annotations

from transformers import AutoTokenizer, AutoModelForSequenceClassification
import torch
from typing import Dict
import logging

from app.core.config import settings
from app.ml.fingpt_model import FinGPTModel

logger = logging.getLogger(__name__)


class FinBERTModel:
    """Wrapper for FinBERT sentiment analysis model."""

    def __init__(self, model_name: str = "ProsusAI/finbert", device: str = "cpu"):
        """
        Initialize FinBERT model.

        Args:
            model_name: Hugging Face model identifier
            device: Device to run model on ("cpu" or "cuda")
        """
        logger.info(f"Loading FinBERT model: {model_name}")

        try:
            self.tokenizer = AutoTokenizer.from_pretrained(model_name)
            self.model = AutoModelForSequenceClassification.from_pretrained(model_name)
            self.device = torch.device(device if torch.cuda.is_available() else "cpu")
            self.model.to(self.device)
            self.model.eval()

            logger.info(f"FinBERT model loaded successfully on device: {self.device}")
        except Exception as e:
            logger.error(f"Failed to load FinBERT model: {e}")
            raise

    def predict(self, text: str) -> Dict[str, float]:
        """
        Predict sentiment for given text.

        Args:
            text: Input text to analyze

        Returns:
            Dictionary with sentiment scores (bullish, bearish, neutral)
        """
        # Preprocess text
        text = self._preprocess(text)

        # Tokenize
        inputs = self.tokenizer(
            text,
            return_tensors="pt",
            truncation=True,
            max_length=512,
            padding=True,
        ).to(self.device)

        # Predict
        with torch.no_grad():
            outputs = self.model(**inputs)
            predictions = torch.nn.functional.softmax(outputs.logits, dim=-1)

        # Extract probabilities
        # FinBERT outputs: [positive, negative, neutral]
        probs = predictions[0].cpu().numpy()

        return {
            "bullish": float(probs[0]),  # positive → bullish
            "bearish": float(probs[1]),  # negative → bearish
            "neutral": float(probs[2]),  # neutral → neutral
        }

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


# Global model instance (loaded once at startup)
_model = None


def get_model():
    """
    Get or create the configured sentiment model instance (singleton pattern).

    Returns:
        Sentiment model instance
    """
    global _model
    if _model is None:
        provider = settings.MODEL_PROVIDER.strip().lower()
        if provider == "fingpt":
            try:
                model_name = settings.FINGPT_MODEL_NAME or settings.MODEL_NAME
                _model = FinGPTModel(
                    model_name=model_name,
                    device=settings.MODEL_DEVICE,
                    max_new_tokens=settings.FINGPT_MAX_NEW_TOKENS,
                    temperature=settings.FINGPT_TEMPERATURE,
                )
            except Exception:
                logger.exception("FinGPT model load failed; falling back to FinBERT")
                _model = FinBERTModel(
                    model_name=settings.MODEL_NAME, device=settings.MODEL_DEVICE
                )
        else:
            _model = FinBERTModel(
                model_name=settings.MODEL_NAME, device=settings.MODEL_DEVICE
            )
    return _model
