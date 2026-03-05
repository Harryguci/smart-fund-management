"""RAG documents and query endpoints (MVP stub)."""

from fastapi import APIRouter, Depends

from app.core.security import UserContext, require_finance_admin
from app.schemas.rag import (
    RagAnswerResponse,
    RagDocumentsResponse,
    RagQueryRequest,
)

router = APIRouter()

PLACEHOLDER_ANSWER = (
    "No documents are indexed for this fund yet. "
    "Upload and index documents to enable Q&A."
)


@router.get(
    "/{fund_id}/documents",
    response_model=RagDocumentsResponse,
    summary="List indexed documents for a fund",
)
async def get_fund_documents(
    fund_id: str,
    current_user: UserContext = Depends(require_finance_admin),
) -> RagDocumentsResponse:
    """
    List documents that have been indexed for a fund.
    MVP: returns empty list. Phase 2 will return real indexed documents.
    """
    return RagDocumentsResponse(documents=[])


@router.post(
    "/{fund_id}/query",
    response_model=RagAnswerResponse,
    summary="Ask a question about fund documents",
)
async def post_fund_query(
    fund_id: str,
    body: RagQueryRequest,
    current_user: UserContext = Depends(require_finance_admin),
) -> RagAnswerResponse:
    """
    Answer a natural language question using indexed documents for a fund.
    MVP: returns placeholder answer with no sources. Phase 2 will use RAG.
    """
    return RagAnswerResponse(
        answer=PLACEHOLDER_ANSWER,
        confidence=0.0,
        sources=[],
    )
