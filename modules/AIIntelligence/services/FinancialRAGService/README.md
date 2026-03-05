# Financial RAG Service

Document Q&A for funds in the SmartFund admin console. Upload PDFs, ask questions, get AI-assisted answers with sources.

## Requirements

- **PostgreSQL with pgvector**: The `sfms_rag` database must have the `vector` extension. Use an image like `ankane/pgvector` or build from postgres with pgvector.
- **OpenAI API key**: For embeddings (`text-embedding-3-small`) and LLM (`gpt-4o-mini`).

## Quick Start

```bash
# Set environment variables
export DATABASE_URL="postgresql://sfms:your_password@localhost:5432/sfms_rag"
export OPENAI_API_KEY="sk-..."

# Run
cd modules/AIIntelligence/services/FinancialRAGService
poetry install
uvicorn app.main:app --host 0.0.0.0 --port 8001
```

## API

- `GET /api/v1/funds/{fundId}/documents` - List indexed documents
- `POST /api/v1/funds/{fundId}/documents` - Upload PDF (multipart/form-data, field `file`)
- `POST /api/v1/funds/{fundId}/query` - Ask a question (body: `{ "question": "..." }`)

## Configuration

| Variable | Description |
|----------|-------------|
| DATABASE_URL | PostgreSQL connection string for sfms_rag |
| OPENAI_API_KEY | OpenAI API key for embeddings and LLM |
| STORAGE_BASE_PATH | Local path for PDF files (default: ./data/documents) |
| RAG_EMBEDDING_MODEL | Embedding model (default: text-embedding-3-small) |
| RAG_LLM_MODEL | LLM model (default: gpt-4o-mini) |
| RAG_CHUNK_SIZE | Chunk size in tokens (default: 512) |
| RAG_CHUNK_OVERLAP | Overlap between chunks (default: 50) |
| RAG_TOP_K | Number of chunks to retrieve (default: 5) |
