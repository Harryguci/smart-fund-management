from app.services.text_preprocess import (
    clean_extracted_text,
    is_chunk_too_short,
    normalize_unicode,
    remove_repeated_headers_footers,
)


def test_clean_extracted_text_fixes_hyphenation_and_whitespace():
    raw = "Revenue was $1.2\n\n  billion in Q1.\n\nManage-\nment fee is 1.5%."
    cleaned = clean_extracted_text(raw)
    assert "Management fee" in cleaned
    assert "  " not in cleaned


def test_normalize_unicode_preserves_vietnamese_diacritics():
    assert normalize_unicode("Việt Nam") == "Việt Nam"
    assert normalize_unicode("phí quản lý") == "phí quản lý"


def test_remove_repeated_headers_footers():
    pages = [
        (1, "CONFIDENTIAL\nLine one about NAV."),
        (2, "CONFIDENTIAL\nLine two about fees."),
        (3, "CONFIDENTIAL\nLine three about risk."),
    ]
    cleaned = remove_repeated_headers_footers(pages)
    assert all("CONFIDENTIAL" not in text for _, text in cleaned)
    assert "NAV" in cleaned[0][1]


def test_is_chunk_too_short_respects_metadata_prefix():
    short = "Document: Report\nPage: 1\n---\nHi"
    assert is_chunk_too_short(short) is True

    long_body = "Document: Report\nPage: 1\n---\n" + ("x" * 100)
    assert is_chunk_too_short(long_body) is False
