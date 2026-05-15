from app.services.news_context_client import should_fetch_news_context


def test_should_fetch_news_context_for_vietnamese_latest_news_question():
    assert should_fetch_news_context("Tin tức về tập đoàn FPT mới nhất") is True


def test_should_fetch_news_context_for_symbol_only_question():
    assert should_fetch_news_context("Thông tin về cổ phiếu FPT") is True


def test_should_not_fetch_news_context_for_empty_question():
    assert should_fetch_news_context("") is False
