"""Lightweight server-side routing hints for fund Q&A (document-only vs hybrid)."""

from __future__ import annotations

from app.core.config import settings

_ASCII_DOC_HINTS = (
    "pdf",
    "prospectus",
    "uploaded document",
    "the document",
    "fund prospectus",
    "terms in the",
)

_VI_DOC_HINTS = (
    "tài liệu",
    "điều lệ",
    "điều khoản",
    "văn bản",
)


def client_requested_documents(context: dict | None) -> bool:
    """True when the client explicitly asked for document-only context."""
    if not isinstance(context, dict):
        return False
    if context.get("documentOnly"):
        return True
    focus = context.get("focus")
    return isinstance(focus, str) and focus.lower() == "documents"


def infer_document_focus_from_question(question: str) -> bool:
    """
    Heuristic: user is asking about on-file legal/prospectus material, not live metrics.
    """
    if not question or not question.strip():
        return False
    ql = question.lower()
    if any(h in ql for h in _ASCII_DOC_HINTS):
        return True
    return any(h in question for h in _VI_DOC_HINTS)


def effective_document_focus(
    context: dict | None,
    question: str,
    *,
    server_routing_enabled: bool | None = None,
) -> bool:
    """
    Merge client intent with optional server-side inference.
    Client flags always win.
    """
    if client_requested_documents(context):
        return True
    enabled = (
        settings.RAG_SERVER_ROUTING_ENABLED if server_routing_enabled is None else server_routing_enabled
    )
    if not enabled:
        return False
    return infer_document_focus_from_question(question)
