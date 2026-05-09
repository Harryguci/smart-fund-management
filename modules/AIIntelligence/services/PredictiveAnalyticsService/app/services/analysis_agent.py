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
            rsi = latest_feature.rsi_14
            macd = latest_feature.macd
            rsi_str = f"{rsi:.2f}" if rsi is not None else "N/A"
            macd_str = f"{macd:.2f}" if macd is not None else "N/A"
            tech_str = f"RSI: {rsi_str}, MACD: {macd_str}"
            
        sent_str = "Neutral"
        if sentiment:
            score = sentiment.get("sentiment_score", 0)
            if score is not None:
                if score > 0.2: sent_str = "Bullish"
                elif score < -0.2: sent_str = "Bearish"
                sent_str += f" (Score: {score:.2f})"

        news_bullets = "\n".join([f"- {n.get('title')} ({n.get('sentiment_label', 'N/A')})" for n in news])
        
        forecast_str = "N/A"
        if forecast:
            points = forecast.forecast_data
            target_price = points[-1].get("predicted_price") if points else None
            if target_price is not None and forecast.current_price:
                change = ((target_price / forecast.current_price) - 1) * 100
                forecast_str = f"Target: {target_price:.2f} ({change:+.2f}% over {forecast.horizon_days} days)"
            else:
                forecast_str = f"Target: N/A (over {forecast.horizon_days} days)"

        prompt = f"""
Bạn là chuyên viên phân tích tài chính chuyên nghiệp của SmartFund.
Hãy phân tích dữ liệu sau cho mã {symbol} và viết báo cáo đầu tư ngắn gọn bằng Markdown, bằng tiếng Việt.

### DỮ LIỆU THỊ TRƯỜNG
Mã chứng khoán: {symbol}
Chỉ báo kỹ thuật: {tech_str}
Tâm lý thị trường (Sentiment): {sent_str}

### TIN TỨC GẦN ĐÂY
{news_bullets}

### KẾT QUẢ DỰ BÁO AI
Giá hiện tại: {forecast.current_price if forecast else 'N/A'}
{forecast_str}

### YÊU CẦU
1. Tóm tắt tình trạng thị trường hiện tại của {symbol}.
2. Giải thích mối tương quan giữa tâm lý tin tức và các chỉ báo kỹ thuật.
3. Diễn giải kết quả dự báo AI. Bạn có đồng ý với xu hướng dựa trên tâm lý thị trường không?
4. Đưa ra "SmartFund Insight" — tóm tắt rõ ràng, có thể hành động được.
5. Giữ báo cáo chuyên nghiệp, chính xác và ngắn gọn (tối đa 250 từ).
6. Định dạng bằng Markdown (tiêu đề, danh sách).

Báo cáo:
"""
        return prompt

    async def _call_llm(self, prompt: str) -> str:
        """Call the configured LLM provider."""
        if settings.LLM_PROVIDER == "gemini" and settings.GEMINI_API_KEY:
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
                logger.error(f"Gemini LLM call failed: {e}")
                return self._generate_mock_report()
        else:
            return self._generate_mock_report()

    def _generate_mock_report(self) -> str:
        """Generate a placeholder analysis report when no LLM is configured."""
        return f"AI Analysis for {datetime.utcnow().date()}: The market shows balanced signals. (Mock Report)"


async def generate_ticker_report(symbol: str, force_regenerate: bool = False):
    """Convenience function to generate a report."""
    async with feature_store_session_maker() as session:
        repo = FeatureStoreRepository(session)
        service = AnalysisAgentService(repo)
        return await service.generate_report_for_symbol(symbol, force_regenerate=force_regenerate)