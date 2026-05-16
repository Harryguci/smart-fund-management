from app.processing.entity_extractor import extract_entities_and_themes


def test_extract_entities_and_themes_for_macro_news():
    result = extract_entities_and_themes(
        title="Giá vàng và BTC tăng mạnh sau tín hiệu Fed giảm lãi suất",
        summary="Căng thẳng Trung Đông thúc đẩy dòng tiền trú ẩn.",
        content="Gold, Bitcoin và dầu cùng biến động khi thị trường lo ngại conflict tại Middle East.",
        tags=["vàng", "BTC"],
        tickers=[],
    )

    assert "gold" in result["entity_keys"]
    assert "bitcoin" in result["entity_keys"]
    assert "federal-reserve" in result["entity_keys"]
    assert "middle-east" in result["entity_keys"]
    assert "monetary-policy" in result["themes"]
    assert "geopolitical-instability" in result["themes"]
    assert "safe-haven-flow" in result["themes"]


def test_extract_entities_and_themes_includes_company_tickers():
    result = extract_entities_and_themes(
        title="FPT công bố kết quả kinh doanh quý I",
        summary=None,
        content="Lợi nhuận tăng trưởng mạnh.",
        tags=["công nghệ"],
        tickers=["FPT"],
    )

    assert "fpt" in result["entity_keys"]
    assert any(entity["type"] == "ORG_COMPANY" for entity in result["entities"])
    assert "company-specific" in result["themes"]
