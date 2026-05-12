"""FinGPT model wrapper for finance-specific sentiment analysis."""

from __future__ import annotations

import json
import logging
import re
from typing import Dict

import torch
from transformers import pipeline

logger = logging.getLogger(__name__)


class FinGPTModel:
    """Wrapper for FinGPT-style sentiment inference.

    The wrapper prefers a text-classification checkpoint if the configured model
    supports it. If the model is causal/instruct-tuned, it falls back to a small
    prompt-and-parse generation flow.
    """

    def __init__(
        self,
        model_name: str,
        device: str = "cpu",
        max_new_tokens: int = 96,
        temperature: float = 0.2,
    ):
        if not model_name:
            raise ValueError("FinGPT model name must be configured")

        self.model_name = model_name
        self.device = 0 if device == "cuda" and torch.cuda.is_available() else -1
        self.max_new_tokens = max_new_tokens
        self.temperature = temperature
        self.mode = "classification"
        self._pipeline = None

        logger.info("Loading FinGPT model: %s", model_name)

        try:
            self._pipeline = pipeline(
                task="text-classification",
                model=model_name,
                tokenizer=model_name,
                device=self.device,
                return_all_scores=True,
                truncation=True,
            )
            self.mode = "classification"
            logger.info("FinGPT model loaded in classification mode")
            return
        except Exception as classification_error:
            logger.warning(
                "FinGPT classification pipeline unavailable for %s: %s",
                model_name,
                classification_error,
            )

        try:
            # Fallback for instruct-tuned checkpoints.
            self._pipeline = pipeline(
                task="text-generation",
                model=model_name,
                tokenizer=model_name,
                device=self.device,
            )
            self.mode = "generation"
            logger.info("FinGPT model loaded in generation mode")
        except Exception as generation_error:
            logger.error("Failed to load FinGPT model: %s", generation_error)
            raise

    def predict(self, text: str) -> Dict[str, float]:
        """Predict bullish/bearish/neutral probabilities."""
        text = self._preprocess(text)

        if self.mode == "classification":
            return self._predict_with_classifier(text)
        return self._predict_with_generation(text)

    def _predict_with_classifier(self, text: str) -> Dict[str, float]:
        raw = self._pipeline(text)
        scores = self._normalize_classifier_output(raw)
        if scores:
            return scores
        return self._fallback_from_text(text)

    def _predict_with_generation(self, text: str) -> Dict[str, float]:
        prompt = (
            "You are a financial sentiment classifier.\n"
            "Classify the text as bullish, bearish, or neutral.\n"
            "Return JSON only with keys bullish, bearish, neutral and values between 0 and 1.\n\n"
            f"Text:\n{text}\n"
        )

        outputs = self._pipeline(
            prompt,
            max_new_tokens=self.max_new_tokens,
            do_sample=False,
            temperature=self.temperature,
            return_full_text=False,
        )
        generated = outputs[0]["generated_text"] if outputs else ""
        parsed = self._parse_json_scores(generated)
        if parsed:
            return parsed

        label = self._extract_label(generated)
        if label == "bullish":
            return {"bullish": 0.75, "bearish": 0.1, "neutral": 0.15}
        if label == "bearish":
            return {"bullish": 0.1, "bearish": 0.75, "neutral": 0.15}
        if label == "neutral":
            return {"bullish": 0.15, "bearish": 0.15, "neutral": 0.7}
        return self._fallback_from_text(text)

    def _normalize_classifier_output(self, raw_output) -> Dict[str, float]:
        scores_by_label: Dict[str, float] = {}

        candidate_groups = raw_output if isinstance(raw_output, list) else [raw_output]
        first_group = candidate_groups[0] if candidate_groups else []
        if isinstance(first_group, list):
            candidate_items = first_group
        elif isinstance(first_group, dict):
            candidate_items = [first_group]
        else:
            candidate_items = []

        for item in candidate_items:
            label = str(item.get("label", "")).lower()
            score = float(item.get("score", 0.0))
            if "bull" in label or "pos" in label:
                scores_by_label["bullish"] = score
            elif "bear" in label or "neg" in label:
                scores_by_label["bearish"] = score
            elif "neu" in label:
                scores_by_label["neutral"] = score

        if len(scores_by_label) == 3:
            return self._normalize_scores(scores_by_label)

        return {}

    def _parse_json_scores(self, text: str) -> Dict[str, float]:
        match = re.search(r"\{.*\}", text, re.DOTALL)
        if not match:
            return {}

        try:
            payload = json.loads(match.group(0))
        except json.JSONDecodeError:
            return {}

        scores = {
            "bullish": float(payload.get("bullish", 0.0)),
            "bearish": float(payload.get("bearish", 0.0)),
            "neutral": float(payload.get("neutral", 0.0)),
        }
        return self._normalize_scores(scores)

    def _extract_label(self, text: str) -> str:
        lowered = text.lower()
        if "bullish" in lowered or "positive" in lowered:
            return "bullish"
        if "bearish" in lowered or "negative" in lowered:
            return "bearish"
        if "neutral" in lowered:
            return "neutral"
        return ""

    def _fallback_from_text(self, text: str) -> Dict[str, float]:
        lowered = text.lower()
        bullish_hits = sum(1 for word in ["beat", "growth", "upgrade", "surge", "gain"] if word in lowered)
        bearish_hits = sum(1 for word in ["miss", "decline", "downgrade", "drop", "loss"] if word in lowered)

        if bullish_hits > bearish_hits:
            scores = {"bullish": 0.6, "bearish": 0.2, "neutral": 0.2}
        elif bearish_hits > bullish_hits:
            scores = {"bullish": 0.2, "bearish": 0.6, "neutral": 0.2}
        else:
            scores = {"bullish": 0.2, "bearish": 0.2, "neutral": 0.6}
        return self._normalize_scores(scores)

    @staticmethod
    def _normalize_scores(scores: Dict[str, float]) -> Dict[str, float]:
        total = sum(max(value, 0.0) for value in scores.values())
        if total <= 0:
            return {"bullish": 1 / 3, "bearish": 1 / 3, "neutral": 1 / 3}
        return {key: max(value, 0.0) / total for key, value in scores.items()}

    @staticmethod
    def _preprocess(text: str) -> str:
        text = " ".join(text.split())
        if len(text) > 2000:
            text = text[:2000]
        return text
