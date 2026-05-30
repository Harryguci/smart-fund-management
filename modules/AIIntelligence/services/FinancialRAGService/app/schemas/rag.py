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
    conversationId: Optional[str] = None
    context: Optional[dict] = None
    useWebSearch: bool = False
    webSearchFreshness: Optional[str] = None
    webSearchMaxResults: Optional[int] = None
    language: str = "vi"


class RagSourceItem(BaseModel):
    documentId: str
    title: str
    page: int
    snippet: str
    score: Optional[float] = None
    chunkId: Optional[str] = None
    sourceType: str = "document"
    url: Optional[str] = None
    displayUrl: Optional[str] = None
    publishedAt: Optional[str] = None


class RagAnswerResponse(BaseModel):
    answer: str
    confidence: float
    conversationId: Optional[str] = None
    latencyMs: Optional[float] = None
    disclaimer: Optional[str] = None
    sources: list[RagSourceItem] = Field(default_factory=list)


class RagDocumentItem(BaseModel):
    documentId: str
    title: str
    uploadedAt: str
    docType: str
    status: str = "processing"
    errorMessage: Optional[str] = None


class RagDocumentsResponse(BaseModel):
    documents: list[RagDocumentItem] = Field(default_factory=list)


class RagPublicStatsResponse(BaseModel):
    agentName: str
    version: str
    aiReady: bool
    indexedDocuments: int = 0
    indexedFunds: int = 0
    totalQueries: int = 0
    queriesToday: int = 0


class RagPublicFundItem(BaseModel):
    fundId: str
    documentCount: int = 0


class RagPublicFundsResponse(BaseModel):
    funds: list[RagPublicFundItem] = Field(default_factory=list)


class RagPublicQueryRequest(BaseModel):
    fundId: str
    question: str
    conversationId: Optional[str] = None
    language: str = "vi"
    context: Optional[dict] = None
