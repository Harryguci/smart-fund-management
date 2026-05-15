from app.services.fund_facts_client import extract_date_from_question
from app.services.market_context_client import extract_candidate_symbols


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
