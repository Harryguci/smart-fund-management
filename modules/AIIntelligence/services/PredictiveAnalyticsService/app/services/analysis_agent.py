import asyncio
import logging
from datetime import datetime
from typing import Optional, Dict, Any, List

import httpx

from app.core.config import settings
from app.core.horizon_tiers import TIER_HORIZON_DAYS, TIER_LABELS_VI, ForecastHorizonTier
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.repositories.forecast_model_registry import ForecastModelRegistry
from app.db.session import feature_store_session_maker
from app.integrations.sentiment_client import sentiment_client
from app.schemas.price import PriceForecastResponse
from app.services.boosting_forecast_service import BoostingForecastService
from app.services.docx_generator import DocxReportGenerator
from app.services.forecast_visualization import build_forecast_chart_data, render_forecast_chart
from app.services.horizon_forecast_strategy import (
    build_multi_horizon_summary,
    render_compare_chart,
)
from app.services.price_forecast_service import PriceForecastService
from app.services.transformer_forecast_service import TransformerForecastService

logger = logging.getLogger(__name__)
LLM_REQUEST_TIMEOUT_SECONDS = 30 * 60


class AnalysisAgentService:
    def __init__(self, repo: FeatureStoreRepository):
        self.repo = repo
        self._orchestrator = TransformerForecastService(
            feature_repo=repo,
            model_registry_repo=ForecastModelRegistry(repo.session),
            statistical_service=PriceForecastService(repo),
            boosting_service=BoostingForecastService(repo),
        )

    async def generate_forecast_report(self, symbol: str) -> Optional[Any]:
        """Generate a multi-horizon AI forecast report for a symbol."""
        logger.info("Generating multi-horizon AI analysis report for %s", symbol)

        features = await self.repo.get_latest_features(symbol, limit=5)
        latest_feature = features[0] if features else None

        sentiment_summary = await sentiment_client.get_ticker_sentiment(symbol)
        recent_news = await sentiment_client.get_ticker_news(symbol, limit=5)

        multi = await self._orchestrator.get_multi_horizon_forecast(
            symbol=symbol,
            include_confidence=True,
            force_refresh=False,
            skip_sarima=settings.ANALYSIS_SKIP_SARIMA,
            persist_forecast=False,
        )
        tiers = multi.tiers

        if not latest_feature and not tiers:
            logger.warning("Insufficient data to create report for %s", symbol)
            return None

        prompt = self._build_multi_horizon_prompt(
            symbol=symbol,
            latest_feature=latest_feature,
            sentiment=sentiment_summary,
            news=recent_news,
            tiers=tiers,
            summary=multi.summary,
        )

        try:
            content = await self._call_llm(prompt)

            chart_paths_by_tier: Dict[str, str] = {}
            chart_data_by_tier: Dict[str, Any] = {}
            all_chart_paths: List[str] = []

            for tier_name, fc in tiers.items():
                points = [
                    p.model_dump() if hasattr(p, "model_dump") else dict(p)
                    for p in fc.points
                ]
                chart_path = await asyncio.to_thread(
                    render_forecast_chart,
                    symbol,
                    float(fc.current_price or 0),
                    points,
                )
                if chart_path:
                    chart_paths_by_tier[tier_name] = chart_path
                    all_chart_paths.append(chart_path)
                chart_data_by_tier[tier_name] = build_forecast_chart_data(
                    symbol=symbol,
                    current_price=fc.current_price,
                    forecast_points=points,
                )

            compare_path, compare_data = await asyncio.to_thread(
                render_compare_chart, symbol, tiers
            )
            if compare_path:
                all_chart_paths.append(compare_path)

            forecasts_by_tier = {
                tier: {
                    "horizon_days": fc.horizon_days,
                    "current_price": fc.current_price,
                    "model_version": fc.model_version,
                    "confidence_level": fc.confidence_level,
                    "target_price": fc.points[-1].predicted_price if fc.points else None,
                    "change_pct": next(
                        (s.change_pct for s in multi.summary if s.tier == tier),
                        None,
                    ),
                }
                for tier, fc in tiers.items()
            }

            medium_fc = tiers.get("medium")
            metadata = {
                "sentiment_score": sentiment_summary.get("sentiment_score") if sentiment_summary else None,
                "rsi": latest_feature.rsi_14 if latest_feature else None,
                "model_version": medium_fc.model_version if medium_fc else "multi-tier",
                "llm_provider": settings.LLM_PROVIDER,
                "chart_paths": all_chart_paths,
                "chart_paths_by_tier": chart_paths_by_tier,
                "chart_data_by_tier": chart_data_by_tier,
                "forecasts_by_tier": forecasts_by_tier,
                "horizon_summary_table": [s.model_dump() for s in multi.summary],
                "compare_chart_path": compare_path,
                "compare_chart_data": compare_data,
            }

            primary_forecast_id = None
            if medium_fc:
                stored = await self.repo.get_latest_forecast(symbol, forecast_tier="medium")
                primary_forecast_id = stored.id if stored else None

            report = await self.repo.save_analysis_report(
                symbol=symbol,
                content=content,
                metadata_json=metadata,
                forecast_id=primary_forecast_id,
                status="pending",
            )

            docx_gen = DocxReportGenerator(symbol)
            file_path = docx_gen.generate(
                content=content,
                report_id=report.id,
                metadata=metadata,
                chart_paths=all_chart_paths,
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
            logger.error("Failed to create AI report for %s: %s", symbol, e, exc_info=True)
            try:
                await self.repo.session.rollback()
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

    def _format_tier_forecast_block(
        self, tier: ForecastHorizonTier, fc: Optional[PriceForecastResponse]
    ) -> str:
        if not fc or not fc.points:
            return f"- Không có dữ liệu dự báo {TIER_LABELS_VI[tier]}"
        target = fc.points[-1].predicted_price
        change = ""
        if fc.current_price and fc.current_price > 0:
            change = f" ({((target / fc.current_price) - 1) * 100:+.2f}%)"
        return (
            f"- Giá hiện tại: {fc.current_price:,.2f}\n"
            f"- Mục tiêu {TIER_HORIZON_DAYS[tier]} ngày: {target:,.2f}{change}\n"
            f"- Mô hình: {fc.model_version}, độ tin cậy: {fc.confidence_level:.0%}"
        )

    def _build_multi_horizon_prompt(
        self,
        symbol: str,
        latest_feature: Any,
        sentiment: Optional[Dict[str, Any]],
        news: List[Dict[str, Any]],
        tiers: Dict[str, PriceForecastResponse],
        summary: List[Any],
    ) -> str:
        """Build multi-horizon analysis prompt for the LLM."""
        tech_str = "Không có dữ liệu"
        if latest_feature:
            rsi = latest_feature.rsi_14
            macd = latest_feature.macd
            rsi_str = f"{rsi:.2f}" if rsi is not None else "N/A"
            macd_str = f"{macd:.2f}" if macd is not None else "N/A"
            tech_str = f"RSI(14): {rsi_str}, MACD: {macd_str}"

        sent_str = "Trung lập"
        if sentiment:
            score = sentiment.get("sentiment_score", 0)
            if score is not None:
                if score > 0.2:
                    sent_str = f"Tích cực (điểm: {score:.2f})"
                elif score < -0.2:
                    sent_str = f"Tiêu cực (điểm: {score:.2f})"
                else:
                    sent_str = f"Trung lập (điểm: {score:.2f})"

        news_bullets = "\n".join(
            [f"- {n.get('title')} ({n.get('sentiment_label', 'N/A')})" for n in news]
        ) or "- Không có tin tức gần đây"

        short_block = self._format_tier_forecast_block(
            ForecastHorizonTier.SHORT, tiers.get("short")
        )
        medium_block = self._format_tier_forecast_block(
            ForecastHorizonTier.MEDIUM, tiers.get("medium")
        )
        long_block = self._format_tier_forecast_block(
            ForecastHorizonTier.LONG, tiers.get("long")
        )

        summary_lines = "\n".join(
            [
                f"| {s.tier} | {s.horizon_days} | {s.target_price or 'N/A'} | {s.change_pct or 'N/A'}% | {s.model_version or 'N/A'} |"
                for s in summary
            ]
        )

        return f"""
Bạn là chuyên gia phân tích tài chính của SmartFund.
Viết báo cáo đầu tư chi tiết bằng tiếng Việt, định dạng Markdown cho mã {symbol}.

### DỮ LIỆU THỊ TRƯỜNG
- Mã: {symbol}
- Chỉ báo kỹ thuật: {tech_str}
- Tâm lý thị trường: {sent_str}

### TIN TỨC GẦN ĐÂY
{news_bullets}

### DỰ BÁO AI THEO KHUNG THỜI GIAN
**Ngắn hạn (7 ngày)**
{short_block}

**Trung hạn (30 ngày)**
{medium_block}

**Dài hạn (90 ngày)**
{long_block}

### BẢNG TÓM TẮT
| Khung | Ngày | Mục tiêu | % thay đổi | Mô hình |
|-------|------|----------|------------|---------|
{summary_lines}

### YÊU CẦU CẤU TRÚC BÁO CÁO
Viết báo cáo với các section Markdown sau (800-1200 từ):
1. ## Tóm tắt điều hành — 3-5 câu nêu xu hướng tổng thể
2. ## Ngắn hạn (7 ngày) — phân tích momentum, RSI/MACD, sentiment và tin tức; đánh giá dự báo ngắn hạn
3. ## Trung hạn (30 ngày) — xu hướng kỹ thuật và dự báo trung hạn; mức hỗ trợ/kháng cự gợi ý
4. ## Dài hạn (90 ngày) — xu hướng dài, biến động, rủi ro; lưu ý độ không chắc chắn cao hơn
5. ## So sánh khung thời gian — bảng hoặc bullet so sánh % thay đổi và mức tin cậy giữa 3 khung
6. ## Khuyến nghị SmartFund — hành động cụ thể (theo dõi / tích lũy / giảm tỷ trọng) kèm điều kiện kích hoạt

Giữ giọng văn chuyên nghiệp, dựa trên dữ liệu. Không đưa lời khuyên mua/bán tuyệt đối.

Báo cáo:
"""

    async def _call_llm(self, prompt: str) -> str:
        """Call the configured LLM provider."""
        provider = settings.LLM_PROVIDER.strip().lower()

        if provider == "deepseek" and settings.DEEPSEEK_API_KEY:
            result = await self._call_deepseek(prompt)
            if result:
                return result
            logger.error(
                "DeepSeek returned no content (model=%s); refusing sample fallback — "
                "check DEEPSEEK_API_KEY and LLM_MODEL",
                settings.LLM_MODEL,
            )
            raise RuntimeError(
                f"LLM provider '{provider}' failed for analysis report "
                f"(model={settings.LLM_MODEL})"
            )
        if not settings.DEEPSEEK_API_KEY:
            logger.error("DEEPSEEK_API_KEY is not set; cannot generate AI analysis report")
        return self._generate_mock_report()

    async def _call_deepseek(self, prompt: str) -> str:
        """Call the DeepSeek chat completion API."""
        base_url = settings.DEEPSEEK_BASE_URL.rstrip("/")
        if not base_url:
            return ""

        url = f"{base_url}/chat/completions"
        headers = {
            "Content-Type": "application/json",
            "Authorization": f"Bearer {settings.DEEPSEEK_API_KEY}",
        }

        max_tokens = max(settings.LLM_MAX_TOKENS, 2500)

        payload = {
            "model": settings.LLM_MODEL,
            "messages": [
                {
                    "role": "system",
                    "content": (
                        "You are DeepSeek, a finance-specialized analysis model. "
                        "Produce detailed, evidence-based multi-horizon investment commentary in Vietnamese."
                    ),
                },
                {"role": "user", "content": prompt},
            ],
            "temperature": settings.LLM_TEMPERATURE,
            "max_tokens": max_tokens,
        }

        try:
            async with httpx.AsyncClient(timeout=LLM_REQUEST_TIMEOUT_SECONDS) as client:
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
            logger.error(
                "DeepSeek call failed (model=%s, url=%s): %s",
                settings.LLM_MODEL,
                url,
                e,
            )
            if hasattr(e, "response") and e.response is not None:
                logger.error("DeepSeek response body: %s", e.response.text[:500])
        return ""

    def _generate_mock_report(self) -> str:
        """Generate a fallback sample report if no LLM is configured."""
        return (
            f"## Tóm tắt điều hành\n"
            f"Báo cáo mẫu cho {datetime.utcnow().date()}: thị trường cân bằng.\n\n"
            f"## Ngắn hạn (7 ngày)\nDữ liệu mẫu.\n\n"
            f"## Trung hạn (30 ngày)\nDữ liệu mẫu.\n\n"
            f"## Dài hạn (90 ngày)\nDữ liệu mẫu.\n\n"
            f"## Khuyến nghị SmartFund\nTheo dõi thêm."
        )


async def generate_ticker_report(symbol: str, force_regenerate: bool = False):
    """Utility function to generate a report."""
    async with feature_store_session_maker() as session:
        repo = FeatureStoreRepository(session)
        service = AnalysisAgentService(repo)
        return await service.generate_report_for_symbol(symbol, force_regenerate=force_regenerate)
