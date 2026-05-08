import logging
import json
from datetime import datetime
from typing import Optional, Dict, Any, List

from app.core.config import settings
from app.db.repositories.feature_store import FeatureStoreRepository
from app.integrations.sentiment_client import sentiment_client
from app.db.session import feature_store_session_maker
from app.services.docx_generator import DocxReportGenerator

logger = logging.getLogger(__name__)

class AnalysisAgentService:
    def __init__(self, repo: FeatureStoreRepository):
        self.repo = repo

    async def generate_forecast_report(self, symbol: str) -> Optional[Any]:
        """
        Generate a comprehensive AI report for a ticker forecast.
        Combines technical features, news sentiment, and forecast results.
        Also generates a .docx file and stores its path in the DB.
        """
        logger.info(f"Generating AI analysis report for {symbol}...")
        
        # 1. Gather Context
        # A. Latest features (technical indicators)
        features = await self.repo.get_latest_features(symbol, limit=5)
        latest_feature = features[0] if features else None
        
        # B. News Sentiment
        sentiment_summary = await sentiment_client.get_ticker_sentiment(symbol)
        recent_news = await sentiment_client.get_ticker_news(symbol, limit=3)
        
        # C. Latest Forecast
        forecast = await self.repo.get_latest_forecast(symbol)
        
        if not latest_feature and not forecast:
            logger.warning(f"Insufficient data to generate report for {symbol}")
            return None

        # 2. Build Prompt
        prompt = self._build_analysis_prompt(
            symbol=symbol,
            latest_feature=latest_feature,
            sentiment=sentiment_summary,
            news=recent_news,
            forecast=forecast
        )

        # 3. Call LLM
        try:
            content = await self._call_llm(prompt)
            
            # 4. Build Metadata
            metadata = {
                "sentiment_score": sentiment_summary.get("sentiment_score") if sentiment_summary else None,
                "rsi": latest_feature.rsi_14 if latest_feature else None,
                "model_version": forecast.model_version if forecast else "baseline"
            }
            
            # 5. Save Report to DB (initial status = "pending")
            report = await self.repo.save_analysis_report(
                symbol=symbol,
                content=content,
                metadata_json=metadata,
                forecast_id=forecast.id if forecast else None,
                status="pending"
            )
            
            # 6. Generate .docx file
            docx_gen = DocxReportGenerator(symbol)
            file_path = docx_gen.generate(
                content=content,
                report_id=report.id,
                metadata=metadata
            )
            
            # 7. Update report with file path and final status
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
            logger.error(f"Failed to generate AI report for {symbol}: {e}")
            # Save failed status
            try:
                await self.repo.save_analysis_report(
                    symbol=symbol,
                    content="",
                    metadata_json={"error": str(e)},
                    status="failed",
                    error_message=str(e)
                )
            except Exception:
                pass
            return None

    async def generate_report_for_symbol(
        self,
        symbol: str,
        force_regenerate: bool = False
    ) -> Optional[Any]:
        """
        Generate (or regenerate) an analysis report for a single symbol.
        If force_regenerate is True, replaces the latest report.
        """
        if not force_regenerate:
            existing = await self.repo.get_latest_analysis_report(symbol)
            if existing and existing.status == "completed":
                logger.info(f"Report already exists for {symbol}, skipping (use force_regenerate=True to override)")
                return existing
        
        return await self.generate_forecast_report(symbol)

    def _build_analysis_prompt(
        self, 
        symbol: str, 
        latest_feature: Any, 
        sentiment: Optional[Dict[str, Any]], 
        news: List[Dict[str, Any]], 
        forecast: Any
    ) -> str:
        """Construct the prompt for the LLM."""
        
        tech_str = "N/A"
        if latest_feature:
            tech_str = f"RSI: {latest_feature.rsi_14:.2f}, MACD: {latest_feature.macd:.2f}"
            
        sent_str = "Neutral"
        if sentiment:
            score = sentiment.get("sentiment_score", 0)
            if score > 0.2: sent_str = "Bullish"
            elif score < -0.2: sent_str = "Bearish"
            sent_str += f" (Score: {score:.2f})"

        news_bullets = "\n".join([f"- {n.get('title')} ({n.get('sentiment_label')})" for n in news])
        
        forecast_str = "N/A"
        if forecast:
            points = forecast.forecast_data
            target_price = points[-1].get("predicted_price") if points else 0
            change = ((target_price / forecast.current_price) - 1) * 100 if forecast.current_price else 0
            forecast_str = f"Target: {target_price:.2f} ({change:+.2f}% over {forecast.horizon_days} days)"

        prompt = f"""
You are a professional financial analyst agent for SmartFund. 
Analyze the following data for {symbol} and provide a concise investment report in Markdown.

### MARKET DATA
Ticker: {symbol}
Technical Indicators: {tech_str}
Sentiment: {sent_str}

### RECENT NEWS
{news_bullets}

### AI FORECAST MODEL RESULTS
Current Price: {forecast.current_price if forecast else 'N/A'}
{forecast_str}

### INSTRUCTIONS
1. Summarize the current market state for {symbol}.
2. Explain the correlation between news sentiment and technical indicators.
3. Interpret the AI forecast results. Do you agree with the direction based on the sentiment?
4. Provide a "SmartFund Insight" - a clear, actionable summary.
5. Keep the report professional, factual, and concise (max 250 words).
6. Format using Markdown (headings, bullets).

Report:
"""
        return prompt

    async def _call_llm(self, prompt: str) -> str:
        """Call the configured LLM provider."""
        if settings.LLM_PROVIDER == "gemini":
            from langchain_google_genai import ChatGoogleGenerativeAI
            
            llm = ChatGoogleGenerativeAI(
                model=settings.LLM_MODEL,
                google_api_key=settings.GEMINI_API_KEY,
                temperature=settings.LLM_TEMPERATURE,
                max_output_tokens=settings.LLM_MAX_TOKENS,
            )
            response = await llm.ainvoke(prompt)
            return response.content or ""
        else:
            # Placeholder for OpenAI or others
            return f"AI Analysis for {datetime.utcnow().date()}: The market shows balanced signals. (Mock Report)"


async def generate_ticker_report(symbol: str, force_regenerate: bool = False):
    """Convenience function to generate a report."""
    async with feature_store_session_maker() as session:
        repo = FeatureStoreRepository(session)
        service = AnalysisAgentService(repo)
        return await service.generate_report_for_symbol(symbol, force_regenerate=force_regenerate)