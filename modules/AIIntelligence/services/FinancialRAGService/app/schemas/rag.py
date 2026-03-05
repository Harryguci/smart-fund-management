"""Schemas for RAG documents and query API."""

from typing import Optional

from pydantic import BaseModel, Field


class RagQueryFilters(BaseModel):
    """Optional filters for RAG query (MVP: ignored)."""

    docTypes: Optional[list[str]] = None
    fromDate: Optional[str] = None
    toDate: Optional[str] = None


class RagQueryRequest(BaseModel):
    question: str
    filters: Optional[RagQueryFilters] = None


class RagSourceItem(BaseModel):
    documentId: str
    title: str
    page: int
    snippet: str


class RagAnswerResponse(BaseModel):
    answer: str
    confidence: float
    sources: list[RagSourceItem] = Field(default_factory=list)


class RagDocumentItem(BaseModel):
    documentId: str
    title: str
    uploadedAt: str
    docType: str


class RagDocumentsResponse(BaseModel):
    documents: list[RagDocumentItem] = Field(default_factory=list)
