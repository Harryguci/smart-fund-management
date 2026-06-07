from app.services.news_context_client import extract_news_entity_filters, should_fetch_news_context


def test_should_fetch_news_context_for_vietnamese_latest_news_question():
    assert should_fetch_news_context("Tin tức về tập đoàn FPT mới nhất") is True


def test_should_fetch_news_context_for_symbol_only_question():
    assert should_fetch_news_context("Thông tin về cổ phiếu FPT") is True


def test_should_fetch_news_context_for_company_name_question():
    assert should_fetch_news_context("Tin tức mới nhất về Vingroup") is True


def test_should_not_fetch_news_context_for_empty_question():
    assert should_fetch_news_context("") is False


def test_should_fetch_news_context_for_macro_entity_question():
    assert should_fetch_news_context("Giá vàng và BTC bị ảnh hưởng bởi Fed và căng thẳng Trung Đông?") is True


def test_extract_news_entity_filters_for_macro_question():
    entities, themes = extract_news_entity_filters(
        "Gold và BTC biến động vì Fed rate cut và conflict ở Middle East"
    )

    assert "gold" in entities
    assert "bitcoin" in entities
    assert "federal-reserve" in entities
    assert "middle-east" in entities
    assert "monetary-policy" in themes
    assert "geopolitical-instability" in themes
