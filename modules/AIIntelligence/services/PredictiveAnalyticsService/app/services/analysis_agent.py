import logging
from datetime import datetime
from typing import Optional, Dict, Any, List

import httpx

from app.core.config import settings
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.session import feature_store_session_maker
from app.integrations.sentiment_client import sentiment_client
from app.services.docx_generator import DocxReportGenerator
from app.services.forecast_visualization import render_forecast_chart

logger = logging.getLogger(__name__)


class AnalysisAgentService:
    def __init__(self, repo: FeatureStoreRepository):
        self.repo = repo

    async def generate_forecast_report(self, symbol: str) -> Optional[Any]:
        """Generate an AI forecast report for a symbol."""
        logger.info("Generating AI analysis report for %s", symbol)

        features = await self.repo.get_latest_features(symbol, limit=5)
        latest_feature = features[0] if features else None

        sentiment_summary = await sentiment_client.get_ticker_sentiment(symbol)
        recent_news = await sentiment_client.get_ticker_news(symbol, limit=3)
        forecast = await self.repo.get_latest_forecast(symbol)

        if not latest_feature and not forecast:
            logger.warning("Insufficient data to create report for %s", symbol)
            return None

        prompt = self._build_analysis_prompt(
            symbol=symbol,
            latest_feature=latest_feature,
            sentiment=sentiment_summary,
            news=recent_news,
            forecast=forecast,
        )

        try:
            content = await self._call_llm(prompt)
            chart_paths: list[str] = []
            if forecast:
                chart_path = render_forecast_chart(
                    symbol=symbol,
                    current_price=float(forecast.current_price or 0),
                    forecast_points=forecast.forecast_data or [],
                )
                if chart_path:
                    chart_paths.append(chart_path)

            metadata = {
                "sentiment_score": sentiment_summary.get("sentiment_score") if sentiment_summary else None,
                "rsi": latest_feature.rsi_14 if latest_feature else None,
                "model_version": forecast.model_version if forecast else "baseline",
                "llm_provider": settings.LLM_PROVIDER,
                "chart_paths": chart_paths,
            }

            report = await self.repo.save_analysis_report(
                symbol=symbol,
                content=content,
                metadata_json=metadata,
                forecast_id=forecast.id if forecast else None,
                status="pending",
            )

            docx_gen = DocxReportGenerator(symbol)
            file_path = docx_gen.generate(
                content=content,
                report_id=report.id,
                metadata=metadata,
                chart_paths=chart_paths,
            )

            if file_path:
                report.file_path = file_path
                report.status = "completed"
            else:
                report.status = "failed"
                report.error_message = "DOCX generation failed"

            await self.repo.session.commit()
            await self.repo.session.refresh(report)
            return report
        except Exception as e:
            logger.error("Failed to create AI report for %s: %s", symbol, e)
            try:
                await self.repo.save_analysis_report(
                    symbol=symbol,
                    content="",
                    metadata_json={"error": str(e)},
                    status="failed",
                    error_message=str(e),
                )
            except Exception:
                pass
            return None

    async def generate_report_for_symbol(
        self,
        symbol: str,
        force_regenerate: bool = False,
    ) -> Optional[Any]:
        """Generate or reuse a report for a symbol."""
        if not force_regenerate:
            today_utc = datetime.utcnow().date()
            existing = await self.repo.get_completed_analysis_report_for_date(symbol, today_utc)
            if existing:
                logger.info(
                    "Report already exists for %s on %s, skipping",
                    symbol,
                    existing.generated_at.date().isoformat(),
                )
                return existing

        return await self.generate_forecast_report(symbol)

    def _build_analysis_prompt(
        self,
        symbol: str,
        latest_feature: Any,
        sentiment: Optional[Dict[str, Any]],
        news: List[Dict[str, Any]],
        forecast: Any,
    ) -> str:
        """Build the prompt for the LLM."""
        tech_str = "No data"
        if latest_feature:
            rsi = latest_feature.rsi_14
            macd = latest_feature.macd
            rsi_str = f"{rsi:.2f}" if rsi is not None else "N/A"
            macd_str = f"{macd:.2f}" if macd is not None else "N/A"
            tech_str = f"RSI: {rsi_str}, MACD: {macd_str}"

        sent_str = "Neutral"
        if sentiment:
            score = sentiment.get("sentiment_score", 0)
            if score is not None:
                if score > 0.2:
                    sent_str = f"Positive (score: {score:.2f})"
                elif score < -0.2:
                    sent_str = f"Negative (score: {score:.2f})"
                else:
                    sent_str = f"Neutral (score: {score:.2f})"

        news_bullets = "\n".join([f"- {n.get('title')} ({n.get('sentiment_label', 'N/A')})" for n in news])

        forecast_str = "No data"
        if forecast:
            points = forecast.forecast_data
            target_price = points[-1].get("predicted_price") if points else None
            if target_price is not None and forecast.current_price:
                change = ((target_price / forecast.current_price) - 1) * 100
                forecast_str = f"Target: {target_price:.2f} ({change:+.2f}% in {forecast.horizon_days} days)"
            else:
                forecast_str = f"Target: No data (in {forecast.horizon_days} days)"

        return f"""
You are a professional financial analyst for SmartFund.
Write a concise investment report in Markdown and Vietnamese for {symbol}.

### MARKET DATA
Symbol: {symbol}
Technical indicators: {tech_str}
Market sentiment: {sent_str}

### RECENT NEWS
{news_bullets}

### AI FORECAST
Current price: {forecast.current_price if forecast else 'N/A'}
{forecast_str}

### REQUIREMENTS
1. Summarize the current market condition of {symbol}.
2. Explain the relationship between sentiment and technical indicators.
3. Explain the AI forecast result and whether you agree with the trend.
4. Provide a "SmartFund Insight" with actionable summary.
5. Keep it professional, accurate, and concise (max 250 words).
6. Use Markdown formatting.

Report:
"""

    async def _call_llm(self, prompt: str) -> str:
        """Call the configured LLM provider."""
        provider = settings.LLM_PROVIDER.strip().lower()

        if provider == "fingpt":
            result = await self._call_fingpt(prompt)
            if result:
                return result
            logger.warning("FinGPT call failed, falling back to Gemini/mock report")

        if provider == "gemini" and settings.GEMINI_API_KEY:
            try:
                from langchain_google_genai import ChatGoogleGenerativeAI

                llm = ChatGoogleGenerativeAI(
                    model=settings.LLM_MODEL,
                    google_api_key=settings.GEMINI_API_KEY,
                    temperature=settings.LLM_TEMPERATURE,
                    max_output_tokens=settings.LLM_MAX_TOKENS,
                )
                response = await llm.ainvoke(prompt)
                return response.content or ""
            except Exception as e:
                logger.error("Gemini call failed: %s", e)
                return self._generate_mock_report()
        return self._generate_mock_report()

    async def _call_fingpt(self, prompt: str) -> str:
        """Call a FinGPT checkpoint exposed through an OpenAI-compatible endpoint."""
        base_url = (settings.FINGPT_LLM_BASE_URL or "").rstrip("/")
        if not base_url:
            return ""

        url = f"{base_url}/chat/completions"
        headers = {"Content-Type": "application/json"}
        if settings.FINGPT_LLM_API_KEY:
            headers["Authorization"] = f"Bearer {settings.FINGPT_LLM_API_KEY}"

        payload = {
            "model": settings.FINGPT_LLM_MODEL,
            "messages": [
                {
                    "role": "system",
                    "content": (
                        "You are FinGPT, a finance-specialized analysis model. "
                        "Produce concise, evidence-based investment commentary."
                    ),
                },
                {"role": "user", "content": prompt},
            ],
            "temperature": settings.LLM_TEMPERATURE,
            "max_tokens": settings.LLM_MAX_TOKENS,
        }

        try:
            async with httpx.AsyncClient(timeout=30.0) as client:
                response = await client.post(url, headers=headers, json=payload)
                response.raise_for_status()
                body = response.json()
                choices = body.get("choices") or []
                if choices:
                    message = choices[0].get("message", {})
                    content = message.get("content")
                    if content:
                        return str(content)
        except Exception as e:
            logger.error("FinGPT call failed: %s", e)
        return ""

    def _generate_mock_report(self) -> str:
        """Generate a fallback sample report if no LLM is configured."""
        return f"AI analysis for {datetime.utcnow().date()}: the market shows balanced signals. (Sample report)"


async def generate_ticker_report(symbol: str, force_regenerate: bool = False):
    """Utility function to generate a report."""
    async with feature_store_session_maker() as session:
        repo = FeatureStoreRepository(session)
        service = AnalysisAgentService(repo)
        return await service.generate_report_for_symbol(symbol, force_regenerate=force_regenerate)
