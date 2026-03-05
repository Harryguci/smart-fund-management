# Financial RAG Service – Architecture

**Status**: Phase 2 implemented  
**Service**: FinancialRAGService (Python FastAPI, port 8001)

---

## Purpose

Provide document Q&A for funds in the finance admin console. The admin Funds page shows a **FundRagPanel** (ask questions about the selected fund, upload PDFs); the Risk page uses RAG for "AI-assisted explanation" when reviewing a breach.

---

## API Endpoints

| Method | Path (at service) | Description |
|--------|-------------------|-------------|
| GET | `/api/v1/funds/{fundId}/documents` | List indexed documents for the fund |
| POST | `/api/v1/funds/{fundId}/documents` | Upload a PDF (multipart, field `file`) |
| POST | `/api/v1/funds/{fundId}/query` | Ask a question; body `{ "question", "filters"?: {...} }` |

Gateway exposes these as `/api/rag/v1/funds/{fundId}/documents` and `/api/rag/v1/funds/{fundId}/query` with `FinanceAdminOnly` policy.

---

## Implementation (Phase 2)

- **Document storage**: PDFs saved to local filesystem (configurable `STORAGE_BASE_PATH`); metadata in PostgreSQL `sfms_rag.rag_documents`.
- **Ingestion**: PyMuPDF text extraction, chunking (512 tokens, 50 overlap), OpenAI `text-embedding-3-small` embeddings, persisted to `sfms_rag.rag_chunks` with pgvector.
- **RAG query**: Embed question, cosine-similarity search for top-k chunks, context + question sent to `gpt-4o-mini`; return answer, confidence, sources (documentId, title, page, snippet).
- **Fallback**: When DATABASE_URL or OPENAI_API_KEY is unset, endpoints return helpful messages and documents/query behave as stub.

---

## Auth

Same pattern as SentimentAnalysisService and PredictiveAnalyticsService: gateway validates JWT and applies `FinanceAdminOnly`. The Python service decodes claims (no signature verify) and enforces `require_finance_admin` (roles: FinanceSpecialist, Backoffice, Admin).

---

## Configuration

| Variable | Description |
|----------|-------------|
| DATABASE_URL | PostgreSQL connection (e.g. postgresql://sfms:pass@host:5432/sfms_rag) |
| OPENAI_API_KEY | OpenAI API key for embeddings and LLM |
| STORAGE_BASE_PATH | Local path for PDF files |
| RAG_EMBEDDING_MODEL | text-embedding-3-small (default) |
| RAG_LLM_MODEL | gpt-4o-mini (default) |
| RAG_TOP_K | Chunks to retrieve (default: 5) |

---

## Database

Requires PostgreSQL with pgvector. Use image `ankane/pgvector` or build postgres with pgvector. Init script creates `sfms_rag` database and `rag` schema.
