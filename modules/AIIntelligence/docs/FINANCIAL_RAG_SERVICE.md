# Financial RAG Service – Architecture

**Status**: MVP (stub)  
**Service**: FinancialRAGService (Python FastAPI, port 8001)

---

## Purpose

Provide document Q&A for funds in the finance admin console. The admin Funds page shows a **FundRagPanel** (ask questions about the selected fund); the Risk page uses RAG for "AI-assisted explanation" when reviewing a breach. MVP returns stub responses; Phase 2 will add real document indexing and RAG (pgvector, embeddings, LLM).

---

## API Endpoints

| Method | Path (at service) | Description |
|--------|-------------------|-------------|
| GET | `/api/v1/funds/{fundId}/documents` | List indexed documents for the fund (MVP: empty list) |
| POST | `/api/v1/funds/{fundId}/query` | Ask a question; body `{ "question", "filters"?: {...} }` (MVP: placeholder answer, confidence 0, sources []) |

Gateway exposes these as `/api/rag/v1/funds/{fundId}/documents` and `/api/rag/v1/funds/{fundId}/query` with `FinanceAdminOnly` policy.

---

## MVP (Phase 1) Behavior

- **Documents**: Always returns `{ "documents": [] }`.
- **Query**: Ignores filters; returns a fixed message: *"No documents are indexed for this fund yet. Upload and index documents to enable Q&A."* with `confidence: 0` and `sources: []`.

This allows the existing admin UI (FundRagPanel, risk page RAG) to call the API without errors; users see the placeholder until Phase 2 is implemented.

---

## Auth

Same pattern as SentimentAnalysisService and PredictiveAnalyticsService: gateway validates JWT and applies `FinanceAdminOnly`. The Python service decodes claims (no signature verify) and enforces `require_finance_admin` (roles: FinanceSpecialist, Backoffice, Admin).

---

## Phase 2 (later)

- Document upload API and persistent store (e.g. PostgreSQL + file store or S3).
- Chunking and embedding pipeline; pgvector index for semantic search.
- Query: embed question, retrieve top-k chunks, generate answer via LLM (e.g. LangChain + OpenAI or local model).
- Return real `sources` and `confidence` from retrieval and model.
