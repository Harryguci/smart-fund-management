"""Generate natural-language sentiment explanations via DeepSeek."""

from __future__ import annotations

import logging
from typing import List, Optional

import httpx

from app.core.config import settings
from app.schemas.sentiment import TickerSentimentResult
from app.utils.language_utils import normalize_language_code

logger = logging.getLogger(__name__)

_SENTIMENT_VI = {
    "bullish": "tích cực (bullish)",
    "bearish": "tiêu cực (bearish)",
    "neutral": "trung lập (neutral)",
}


class SentimentExplainService:
    """Build prompts and call DeepSeek to explain FinBERT sentiment results."""

    async def explain(
        self,
        snapshot: TickerSentimentResult,
        headline_lines: Optional[List[str]] = None,
        *,
        language: str = "vi",
    ) -> tuple[str, str, str]:
        """
        Returns (explanation_markdown, model, provider).
        """
        lang = normalize_language_code(
            language, default=settings.SENTIMENT_EXPLAIN_DEFAULT_LANGUAGE
        )
        prompt = self._build_prompt(snapshot, headline_lines or [], language=lang)
        provider = settings.LLM_PROVIDER.strip().lower()

        if provider == "deepseek" and settings.DEEPSEEK_API_KEY:
            text = await self._call_deepseek(prompt, language=lang)
            if text:
                return text, settings.LLM_MODEL, "deepseek"

        logger.warning("DeepSeek unavailable; returning template explanation")
        return self._fallback_explanation(snapshot, lang), "template", "fallback"

    def _build_prompt(
        self,
        snapshot: TickerSentimentResult,
        headline_lines: List[str],
        *,
        language: str,
    ) -> str:
        news_block = (
            "\n".join(headline_lines[:8])
            if headline_lines
            else "- (Không có tiêu đề tin trong cửa sổ phân tích)"
            if language == "vi"
            else "- (No recent headlines in the analysis window)"
        )

        if language == "vi":
            sentiment_label = _SENTIMENT_VI.get(snapshot.sentiment, snapshot.sentiment)
            return f"""Bạn là chuyên gia phân tích thị trường vốn Việt Nam tại SmartFund.

**BẮT BUỘC:** Viết TOÀN BỘ câu trả lời bằng tiếng Việt. Không dùng tiếng Anh trừ thuật ngữ chuyên môn trong ngoặc nếu cần.
Dùng Markdown (tiêu đề, gạch đầu dòng). Tối đa 220 từ. Bám sát dữ liệu bên dưới; không bịa giá hoặc sự kiện.

### ẢNH CHỤP TÂM LÝ ({snapshot.ticker})
- Nhãn chủ đạo: {sentiment_label}
- Độ tin cậy: {snapshot.confidence:.2%}
- Điểm số — tích cực: {snapshot.bullish_score:.2%}, tiêu cực: {snapshot.bearish_score:.2%}, trung lập: {snapshot.neutral_score:.2%}
- Số bài phân tích: {snapshot.article_count}
- Khung thời gian (UTC): {snapshot.from_timestamp.isoformat()} → {snapshot.to_timestamp.isoformat()}
- Nguồn dữ liệu: {snapshot.provider_used}

### TIN NỔI BẬT
{news_block}

### YÊU CẦU
1. Giải thích ý nghĩa tâm lý tổng hợp đối với nhà đầu tư theo dõi {snapshot.ticker}.
2. Liên hệ chủ đề tin tức với tỷ lệ tích cực / tiêu cực / trung lập.
3. Nêu hạn chế (cỡ mẫu, khung thời gian, mô hình chỉ phản ánh tin tức, không phải dự báo giá).
4. Kết thúc bằng một dòng **Gợi ý SmartFund**.
"""

        return f"""You are a senior Vietnam capital-markets analyst at SmartFund.

Write the entire response in English.
Use Markdown (headings, short bullets). Max 220 words. Be specific to the data below.

### SENTIMENT SNAPSHOT ({snapshot.ticker})
- Dominant label: {snapshot.sentiment}
- Confidence: {snapshot.confidence:.2%}
- Scores — bullish: {snapshot.bullish_score:.2%}, bearish: {snapshot.bearish_score:.2%}, neutral: {snapshot.neutral_score:.2%}
- Articles analyzed: {snapshot.article_count}
- Window (UTC): {snapshot.from_timestamp.isoformat()} → {snapshot.to_timestamp.isoformat()}
- Data sources: {snapshot.provider_used}

### RECENT HEADLINES
{news_block}

### TASK
1. Explain what the aggregated sentiment means for investors watching {snapshot.ticker}.
2. Connect headline themes to the bullish/bearish/neutral mix.
3. Note limitations (sample size, window, news-sentiment only — not a price forecast).
4. End with a one-line **SmartFund takeaway**.
"""

    async def _call_deepseek(self, prompt: str, *, language: str) -> str:
        base_url = settings.DEEPSEEK_BASE_URL.rstrip("/")
        if not base_url:
            return ""

        lang = normalize_language_code(language, default="vi")
        if lang == "vi":
            system_content = (
                "Bạn là DeepSeek, trợ lý phân tích tài chính cho quản trị quỹ SmartFund. "
                "BẮT BUỘC trả lời hoàn toàn bằng tiếng Việt, văn phong chuyên nghiệp, dùng Markdown rõ ràng. "
                "Không viết đoạn văn bằng tiếng Anh."
            )
        else:
            system_content = (
                "You are DeepSeek, a finance-specialized assistant for fund administrators. "
                "Respond entirely in English. Use clear Markdown."
            )

        url = f"{base_url}/chat/completions"
        headers = {
            "Content-Type": "application/json",
            "Authorization": f"Bearer {settings.DEEPSEEK_API_KEY}",
        }
        payload = {
            "model": settings.LLM_MODEL,
            "messages": [
                {"role": "system", "content": system_content},
                {"role": "user", "content": prompt},
            ],
            "temperature": settings.LLM_TEMPERATURE,
            "max_tokens": settings.LLM_MAX_TOKENS,
        }

        try:
            async with httpx.AsyncClient(timeout=45.0) as client:
                response = await client.post(url, headers=headers, json=payload)
                response.raise_for_status()
                body = response.json()
                choices = body.get("choices") or []
                if choices:
                    content = choices[0].get("message", {}).get("content")
                    if content:
                        return str(content).strip()
        except Exception as exc:
            logger.error("DeepSeek sentiment explain failed: %s", exc)
        return ""

    @staticmethod
    def _fallback_explanation(snapshot: TickerSentimentResult, language: str) -> str:
        if language == "vi":
            label = _SENTIMENT_VI.get(snapshot.sentiment, snapshot.sentiment)
            return (
                f"### Giải thích tâm lý **{snapshot.ticker}**\n\n"
                f"Mô hình FinBERT ghi nhận tâm lý **{label}** "
                f"(độ tin cậy {snapshot.confidence:.0%}) trên **{snapshot.article_count}** bài viết "
                f"trong khung thời gian đã chọn. Cấu hình DeepSeek chưa sẵn sàng — "
                f"vui lòng đặt `DEEPSEEK_API_KEY` cho dịch vụ sentiment.\n\n"
                f"**Gợi ý SmartFund:** Theo dõi thêm tin ETL và chạy lại phân tích khi có thêm bài mới."
            )
        return (
            f"### Sentiment summary for **{snapshot.ticker}**\n\n"
            f"FinBERT labeled sentiment as **{snapshot.sentiment}** "
            f"({snapshot.confidence:.0%} confidence) from **{snapshot.article_count}** articles. "
            f"DeepSeek is not configured (`DEEPSEEK_API_KEY` missing).\n\n"
            f"**SmartFund takeaway:** Re-run after more ETL news is ingested."
        )
