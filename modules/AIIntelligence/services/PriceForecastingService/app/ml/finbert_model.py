from transformers import AutoTokenizer, AutoModelForSequenceClassification
import torch
import numpy as np
from typing import Dict, List, Tuple
import logging

logger = logging.getLogger(__name__)


class FinBERTModel:
    """
    Wrapper for FinBERT sentiment analysis model.
    
    This model is used to analyze market sentiment from financial news
    and integrate it into the price forecasting pipeline.
    """
    
    def __init__(self, model_name: str = "ProsusAI/finbert"):
        """
        Initialize FinBERT model.
        
        Args:
            model_name: Hugging Face model identifier
        """
        logger.info(f"Loading FinBERT model: {model_name}")
        
        self.tokenizer = AutoTokenizer.from_pretrained(model_name)
        self.model = AutoModelForSequenceClassification.from_pretrained(model_name)
        
        self.device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
        self.model.to(self.device)
        self.model.eval()
        
        # Label mapping (FinBERT outputs: positive, negative, neutral)
        self.labels = ["positive", "negative", "neutral"]
        self.label_map = {
            "positive": "bullish",
            "negative": "bearish",
            "neutral": "neutral"
        }
        
        logger.info(f"FinBERT model loaded on {self.device}")
    
    def predict(self, text: str) -> Dict[str, float]:
        """
        Predict sentiment for given text.
        
        Args:
            text: Input text to analyze
            
        Returns:
            Dictionary with sentiment scores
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
        
        return {
            "sentiment": sentiment,
            "confidence": confidence,
            "bullish_score": scores["bullish"],
            "bearish_score": scores["bearish"],
            "neutral_score": scores["neutral"]
        }
    
    def predict_batch(self, texts: List[str]) -> List[Dict[str, float]]:
        """
        Predict sentiment for multiple texts in batch.
        
        Args:
            texts: List of texts to analyze
            
        Returns:
            List of sentiment dictionaries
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
        
        # Convert to sentiment dictionaries
        results = []
        for probs in predictions.cpu().numpy():
            scores = {
                "bullish": float(probs[0]),
                "bearish": float(probs[1]),
                "neutral": float(probs[2])
            }
            sentiment = max(scores, key=scores.get)
            results.append({
                "sentiment": sentiment,
                "confidence": scores[sentiment],
                "bullish_score": scores["bullish"],
                "bearish_score": scores["bearish"],
                "neutral_score": scores["neutral"]
            })
        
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
    
    def calculate_sentiment_score(self, text: str) -> float:
        """
        Calculate a single sentiment score from -1 (bearish) to +1 (bullish).
        
        Args:
            text: Input text
            
        Returns:
            Sentiment score between -1 and 1
        """
        scores = self.predict(text)
        
        # Calculate net sentiment score
        net_score = scores["bullish_score"] - scores["bearish_score"]
        
        return net_score
    
    def adjust_forecast_with_sentiment(
        self, 
        base_forecast: float, 
        sentiment_text: str,
        adjustment_factor: float = 0.1
    ) -> Tuple[float, float]:
        """
        Adjust a price forecast based on sentiment analysis.
        
        Args:
            base_forecast: Base forecast value
            sentiment_text: Text to analyze for sentiment
            adjustment_factor: How much to adjust based on sentiment
            
        Returns:
            Tuple of (adjusted_forecast, adjustment_percentage)
        """
        sentiment_score = self.calculate_sentiment_score(sentiment_text)
        
        # Calculate adjustment
        adjustment = sentiment_score * adjustment_factor
        
        # Apply adjustment
        adjusted_forecast = base_forecast * (1 + adjustment)
        
        return adjusted_forecast, adjustment * 100