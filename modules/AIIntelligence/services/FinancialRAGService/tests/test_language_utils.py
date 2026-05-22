from app.core.config import settings
from app.services.language_utils import contains_vietnamese, resolve_response_language


def test_contains_vietnamese_detects_diacritics():
    assert contains_vietnamese("Quỹ đầu tư NAV") is True
    assert contains_vietnamese("Fund NAV only") is False


def test_resolve_response_language_defaults_to_vietnamese():
    assert resolve_response_language(requested=None, question="What is NAV?") == "vi"


def test_resolve_response_language_honors_explicit_english():
    assert resolve_response_language(requested="en", question="Phí quản lý?") == "en"


def test_resolve_response_language_explicit_vietnamese():
    assert resolve_response_language(requested="vi", question="NAV?") == "vi"


def test_resolve_response_language_accepts_locale_prefix():
    assert resolve_response_language(requested="vi-VN", question="NAV?") == "vi"
    assert resolve_response_language(requested="en-US", question="Phí quản lý?") == "en"


def test_resolve_response_language_detects_vietnamese_question(monkeypatch):
    monkeypatch.setattr(settings, "RAG_DEFAULT_LANGUAGE", "en")
    assert resolve_response_language(requested="", question="Phí quản lý là bao nhiêu?") == "vi"
