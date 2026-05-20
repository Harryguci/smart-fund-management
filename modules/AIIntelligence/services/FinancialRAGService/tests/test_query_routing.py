"""Tests for server-side query routing hints."""

import pytest

from app.services import query_routing as qr


def test_client_requested_documents_focus():
    assert qr.client_requested_documents({"focus": "documents"}) is True
    assert qr.client_requested_documents({"documentOnly": True}) is True


def test_infer_document_focus_pdf_keyword():
    assert qr.infer_document_focus_from_question("What does the PDF say about fees?") is True


def test_infer_document_focus_vietnamese():
    assert qr.infer_document_focus_from_question("Theo điều lệ quỹ, phí quản lý là bao nhiêu?") is True


def test_effective_document_focus_client_wins(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(qr.settings, "RAG_SERVER_ROUTING_ENABLED", True)
    assert (
        qr.effective_document_focus(
            {"focus": "documents"}, "What is today's NAV?"
        )
        is True
    )


def test_effective_document_focus_inference(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(qr.settings, "RAG_SERVER_ROUTING_ENABLED", True)
    assert qr.effective_document_focus(None, "Compare with the uploaded prospectus") is True


def test_effective_document_focus_disabled(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(qr.settings, "RAG_SERVER_ROUTING_ENABLED", False)
    assert qr.effective_document_focus(None, "uploaded prospectus pdf") is False
