from app.services.chunker import (
    _page_for_chunk,
    extract_and_chunk_pdf,
    format_chunk_for_storage,
    _build_full_document_text,
)


def test_page_for_chunk_uses_last_marker():
    chunk = "--- page 1 ---\nintro\n--- page 3 ---\nbody"
    assert _page_for_chunk(chunk) == 3


def test_format_chunk_for_storage_includes_title_and_page():
    text = format_chunk_for_storage(title="Q1 Report", page=2, body="NAV increased.")
    assert "Document: Q1 Report" in text
    assert "Page: 2" in text
    assert "NAV increased." in text


def test_build_full_document_text_includes_page_markers():
    full = _build_full_document_text([(1, "Page one."), (2, "Page two continues sentence.")])
    assert "--- page 1 ---" in full
    assert "--- page 2 ---" in full


def test_extract_and_chunk_pdf_empty_when_no_pages(tmp_path, monkeypatch):
    import fitz

    pdf_path = tmp_path / "empty.pdf"
    doc = fitz.open()
    doc.new_page()
    doc.save(pdf_path)
    doc.close()

    chunks = extract_and_chunk_pdf(pdf_path, title="Empty")
    assert chunks == []
