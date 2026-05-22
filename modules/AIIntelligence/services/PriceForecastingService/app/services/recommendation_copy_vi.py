"""Vietnamese copy for AI trade recommendation user-facing text."""

from __future__ import annotations


def sentiment_label(direction: str) -> str:
    mapping = {
        "bullish": "tích cực",
        "bearish": "tiêu cực",
        "neutral": "trung lập",
    }
    return mapping.get((direction or "").lower(), "trung lập")


def strong_positive_signals() -> str:
    return "Các tín hiệu tích cực mạnh trên mọi khía cạnh phân tích"


def strong_negative_signals() -> str:
    return "Các tín hiệu tiêu cực mạnh trên mọi khía cạnh phân tích"


def multiple_positive_indicators() -> str:
    return "Nhiều chỉ báo hướng tích cực"


def multiple_negative_indicators() -> str:
    return "Nhiều chỉ báo hướng tiêu cực"


def mixed_or_neutral_signals() -> str:
    return "Tín hiệu trộn lẫn hoặc trung lập"


def confidence_below_threshold(confidence: float, threshold: float) -> str:
    return (
        f"Độ tin cậy {confidence:.2f} thấp hơn ngưỡng cấu hình {threshold:.2f}"
    )


def valuation_upside(pct: float) -> str:
    return f"Định giá cho thấy tiềm năng tăng {pct:.1f}%"


def valuation_downside(pct: float) -> str:
    return f"Định giá cho thấy rủi ro giảm {pct:.1f}%"


def forecast_positive_trend(pct: float) -> str:
    return f"Dự báo giá có xu hướng tăng {pct:.1f}%"


def forecast_negative_trend(pct: float) -> str:
    return f"Dự báo giá có xu hướng giảm {pct:.1f}%"


def market_sentiment(direction: str) -> str:
    return f"Tâm lý thị trường đang {sentiment_label(direction)}"


def consider_adding_position(weight: float) -> str:
    return f"Cân nhắc tăng vị thế hiện tại ({weight:.1%} danh mục)"


def risk_portfolio_exposure() -> str:
    return "Mức chiếm danh mục đã cao"


def risk_low_forecast_confidence() -> str:
    return "Độ tin cậy dự báo thấp"


def risk_low_valuation_confidence() -> str:
    return "Độ tin cậy định giá thấp"


def risk_extreme_sentiment() -> str:
    return "Chỉ số tâm lý ở mức cực đoan"


def append_risk_factors(reasoning: str, risk_factors: list[str]) -> str:
    if not risk_factors:
        return reasoning
    return reasoning + f" Rủi ro: {', '.join(risk_factors)}."


def portfolio_insight_bullish_bias() -> str:
    return (
        "Danh mục thiên về mua mạnh — cân nhắc chốt lời một phần "
        "các mã đã tăng tốt"
    )


def portfolio_insight_bearish_bias() -> str:
    return "Danh mục thiên về bán — cân nhắc phòng thủ và giảm rủi ro"


def portfolio_insight_many_buys() -> str:
    return "Nhiều tín hiệu mua — nên ưu tiên 3–5 cơ hội hàng đầu"


def portfolio_insight_low_confidence() -> str:
    return "Độ tin cậy tổng thể thấp — cân nhắc giảm quy mô vị thế"


def portfolio_insight_balanced() -> str:
    return (
        "Danh mục tương đối cân bằng — duy trì phân bổ hiện tại "
        "và tái cân bằng định kỳ"
    )


def fallback_large_cap_buy() -> str:
    return "Dự phòng: cổ phiếu công nghệ lớn với nền tảng cơ bản vững"


def fallback_insufficient_data() -> str:
    return "Dự phòng: không đủ dữ liệu để phân tích chi tiết"


def fallback_limited_data_risk() -> str:
    return "Khuyến nghị dự phòng — dữ liệu hạn chế"


def fallback_inconclusive() -> str:
    return "Phân tích kỹ thuật chưa rõ ràng — nên giữ vị thế hiện tại"


def fallback_analysis_error() -> str:
    return "Lỗi phân tích"


def fallback_portfolio_limited() -> str:
    return "Phân tích dự phòng — dữ liệu hạn chế"
