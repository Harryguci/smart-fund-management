"""
LLM-based news classifier.
"""

from __future__ import annotations

import json
import logging
import re
from typing import List, Optional, Dict, Any

from app.core.config import settings
from app.crawler.cafef_scraper import ArticleDetail

logger = logging.getLogger(__name__)

class LLMClassifier:
    """
    Uses an LLM (Gemini or OpenAI-compatible) to classify news articles.
    Extracts stock tickers and sectors with higher accuracy than regex.
    """

    def __init__(self) -> None:
        self.provider = settings.LLM_PROVIDER.lower()
        self.api_key = settings.LLM_API_KEY
        self.model = settings.LLM_MODEL
        
        self._client: Any = None
        if self.provider == "gemini":
            if not self.api_key:
                logger.warning("LLM_PROVIDER=gemini but LLM_API_KEY is unset; LLM classification disabled")
                self.provider = "none"
                return
            try:
                import google.generativeai as genai
            except ImportError:
                logger.error(
                    "google-generativeai is not installed; LLM classification disabled. "
                    "Rebuild the image after updating dependencies."
                )
                self.provider = "none"
                return
            genai.configure(api_key=self.api_key)
            self._client = genai.GenerativeModel(self.model)
        elif self.provider == "openai-compatible":
            if not settings.LLM_BASE_URL:
                logger.warning("LLM_PROVIDER=openai-compatible but LLM_BASE_URL is unset; LLM disabled")
                self.provider = "none"
                return
            try:
                from openai import AsyncOpenAI
            except ImportError:
                logger.error("openai package is not installed; LLM classification disabled")
                self.provider = "none"
                return
            self._client = AsyncOpenAI(
                api_key=self.api_key or "EMPTY",
                base_url=settings.LLM_BASE_URL,
            )

    async def classify(self, detail: ArticleDetail) -> Dict[str, Any]:
        """
        Classify an article using LLM.
        Returns a dictionary with tickers, sectors, entities, themes, and sentiment.
        """
        if self.provider == "none" or not self._client:
            return {"tickers": [], "sectors": [], "entities": [], "themes": [], "sentiment": "neutral"}

        prompt = self._build_prompt(detail)
        
        try:
            if self.provider == "gemini":
                response = await self._client.generate_content_async(
                    prompt,
                    generation_config={"response_mime_type": "application/json"}
                )
                raw_json = response.text
            else:
                response = await self._client.chat.completions.create(
                    model=self.model,
                    messages=[{"role": "user", "content": prompt}],
                    response_format={"type": "json_object"},
                    temperature=settings.LLM_TEMPERATURE,
                    max_tokens=settings.LLM_MAX_TOKENS,
                )
                raw_json = response.choices[0].message.content

            return self._parse_json(raw_json)
        except Exception as e:
            logger.error("LLM classification error: %s", e)
            return {"tickers": [], "sectors": [], "entities": [], "themes": [], "sentiment": "neutral"}

    def _build_prompt(self, detail: ArticleDetail) -> str:
        return f"""
Analyze the following Vietnamese financial news article and extract structured information.

Title: {detail.title}
Summary: {detail.summary or "N/A"}
Content: {(detail.content or "")[:2000]}

Return a JSON object with exactly these fields:
1. "tickers": A list of stock symbols (3 letters, e.g., ["HPG", "VCB"]) mentioned as the primary subjects of the news.
2. "sectors": A list of relevant financial sectors (e.g., ["Banking", "Real Estate", "Steel", "Retail", "Technology"]).
3. "entities": A list of important market entities like Gold, Bitcoin, Fed, OPEC, Iran, CPI, or tariff decisions.
4. "themes": A list of market themes like ["gold-market", "monetary-policy", "geopolitical-instability", "major-corporate-event"].
5. "sentiment": One of ["positive", "negative", "neutral"].

Example Output:
{{
  "tickers": ["HPG"],
  "sectors": ["Steel"],
  "entities": ["steel", "china"],
  "themes": ["earnings"],
  "sentiment": "positive"
}}

JSON Output:
"""

    def _parse_json(self, raw_json: str) -> Dict[str, Any]:
        # Strip potential markdown code blocks
        clean_json = re.sub(r"```json\s?|\s?```", "", raw_json).strip()
        try:
            data = json.loads(clean_json)
            return {
                "tickers": [t.upper() for t in data.get("tickers", []) if isinstance(t, str)],
                "sectors": data.get("sectors", []),
                "entities": [value for value in data.get("entities", []) if isinstance(value, str)],
                "themes": [value for value in data.get("themes", []) if isinstance(value, str)],
                "sentiment": data.get("sentiment", "neutral").lower()
            }
        except Exception as e:
            logger.warning("Failed to parse LLM JSON: %s. Raw: %s", e, raw_json)
            return {"tickers": [], "sectors": [], "entities": [], "themes": [], "sentiment": "neutral"}
