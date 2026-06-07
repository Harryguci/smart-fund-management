from app.services.fund_facts_client import extract_date_from_question
from app.services.market_context_client import extract_candidate_symbols
from app.services.instrument_resolver import format_instrument_resolution_context, resolve_instrument_symbols


def test_extract_date_from_question_supports_dmy():
    assert extract_date_from_question("Thong tin ve gia tri NAV ngay 14/05/2026") == "2026-05-14"


def test_extract_date_from_question_supports_iso():
    assert extract_date_from_question("NAV on 2026-05-14?") == "2026-05-14"


def test_extract_candidate_symbols_prefers_question_symbols():
    symbols = extract_candidate_symbols("Thong tin ve co phieu FPT va MWG")
    assert symbols == ["FPT", "MWG"]


def test_extract_candidate_symbols_includes_ui_context_symbols():
    symbols = extract_candidate_symbols("Tong hop thi truong", {"symbols": ["fpt", "vn30"]})
    assert symbols == ["FPT", "VN30"]


def test_extract_candidate_symbols_resolves_company_name_aliases():
    symbols = extract_candidate_symbols("Tin tức về Vingroup, Hòa Phát và Bình Sơn")
    assert symbols == ["VIC", "HPG", "BSR"]


def test_resolve_instrument_symbols_supports_query_context_company_names():
    symbols = resolve_instrument_symbols("Tong hop", {"companyNames": ["Vingroup", "FPT"]})
    assert symbols == ["VIC", "FPT"]


def test_format_instrument_resolution_context_includes_canonical_mapping():
    text = format_instrument_resolution_context("Vingroup hien nay ra sao?")
    assert text is not None
    assert "VIC" in text
    assert "Vingroup" in text
