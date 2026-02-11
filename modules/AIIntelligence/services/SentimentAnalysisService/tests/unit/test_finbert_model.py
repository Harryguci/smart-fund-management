"""Unit tests for FinBERT model."""

import pytest
from app.ml.finbert_model import FinBERTModel


@pytest.fixture
def finbert_model():
    """Create FinBERT model instance for testing."""
    return FinBERTModel(model_name="ProsusAI/finbert", device="cpu")


def test_finbert_model_initialization(finbert_model):
    """Test that FinBERT model initializes successfully."""
    assert finbert_model is not None
    assert finbert_model.model is not None
    assert finbert_model.tokenizer is not None


def test_finbert_predict_bullish(finbert_model):
    """Test model correctly identifies bullish sentiment."""
    text = "Apple reports record quarterly earnings, stock soars 15% after hours"
    scores = finbert_model.predict(text)

    assert "bullish" in scores
    assert "bearish" in scores
    assert "neutral" in scores

    # Bullish score should be highest for positive news
    assert scores["bullish"] > scores["bearish"]
    assert scores["bullish"] > scores["neutral"]

    # Scores should sum to approximately 1.0
    total = scores["bullish"] + scores["bearish"] + scores["neutral"]
    assert 0.99 <= total <= 1.01


def test_finbert_predict_bearish(finbert_model):
    """Test model correctly identifies bearish sentiment."""
    text = "Tesla faces massive recall, investors concerned about quality issues"
    scores = finbert_model.predict(text)

    # Bearish score should be highest for negative news
    assert scores["bearish"] > scores["bullish"]


def test_finbert_predict_neutral(finbert_model):
    """Test model correctly identifies neutral sentiment."""
    text = "The stock market closed with mixed results today"
    scores = finbert_model.predict(text)

    # Neutral score should be relatively high
    assert scores["neutral"] > 0.3


def test_finbert_preprocess():
    """Test text preprocessing."""
    model = FinBERTModel()

    # Test whitespace normalization
    text = "This  has   multiple    spaces"
    processed = model._preprocess(text)
    assert "  " not in processed

    # Test truncation
    long_text = "word " * 500
    processed = model._preprocess(long_text)
    assert len(processed) <= 2000
