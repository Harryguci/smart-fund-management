# Financial RAG Service

Document Q&A for funds in the SmartFund admin console. Upload PDFs, ingest asynchronously, ask questions, and get AI-assisted answers with traceable sources. When `FUND_ADMIN_API_BASE_URL` is set, each query also loads **live fund metrics** (NAV, AUM, investor count, etc.) from the Fund Balance admin API using the caller's JWT, merged with PDF retrieval. When enabled, the service can also augment answers with a configurable web-search provider for fresher external context.

This version uses provider patterns:

- LLM provider: `self_hosted` (OpenAI-compatible endpoint) or `gemini` (direct API)
- Embedding provider: hosted VoyageAI (`voyage-large-2-instruct`, 1024 dimensions)
- Web search provider: free DuckDuckGo HTML search by default, optional Brave Search API

The `self_hosted` LLM path can point to a FinGPT checkpoint served behind an OpenAI-compatible endpoint such as vLLM or TGI.

## Data stores and retrieval paths

The service can use **two PostgreSQL databases** (same host or different):

| Variable | Role |
| -------- | ---- |
| **`DATABASE_URL`** | **RAG store**: document metadata, chunked PDF text, **pgvector** embeddings for semantic search over uploads. |
| **`ETL_DATABASE_URL`** (optional) | **ETL/feature store** (`SmartFund_ETL`): canonical rows such as `ai.fund_snapshots`, `ai.investor_cohort_snapshots`, `ai.narrative_documents` produced by [ETLPipelineService](../ETLPipelineService/README.md). |

At query time:

- **PDF knowledge**: question → embedding → **`DATABASE_URL`** similarity search on chunks.
- **Structured ETL context** (when `ETL_DATABASE_URL` is set and the client does not request document-only mode): latest fund/cohort/narrative rows are loaded from **`ETL_DATABASE_URL`** and merged into the LLM prompt (plus optional semantic ranking for narratives — see code).
- **Live APIs**: optional NAV/AUM, portfolio, market, news via gateway-backed HTTP clients (`FUND_ADMIN_API_BASE_URL`, etc.).

```mermaid
flowchart LR
  subgraph ragdb ["DATABASE_URL - sfms_rag"]
    CH[PDF_chunks_pgvector]
  end
  subgraph etldb ["ETL_DATABASE_URL - SmartFund_ETL"]
    FS[fund_snapshots]
    IC[cohort_snapshots]
    ND[narrative_documents]
  end
  Q[User_question]
  Q --> CH
  Q --> FS
  Q --> IC
  Q --> ND
  CH --> LLM[LLM_answer]
  FS --> LLM
  IC --> LLM
  ND --> LLM
```

For deployment options (local dev stack vs **standalone VPS** vs GPU split), see [docs/DEPLOYMENT-VPS.md](docs/DEPLOYMENT-VPS.md) and [docs/DEPLOYMENT-DISTRIBUTED.md](docs/DEPLOYMENT-DISTRIBUTED.md).

## Architecture

```mermaid
flowchart TB
    subgraph fr["FinancialRAGService (FastAPI)"]
        api["API Layer (endpoints)"]
        orch["LangChain Orchestrator"]
        celery["Celery Workers (document ingestion)"]
        subgraph rag["LangChain RAG Chain"]
            ve["VoyageEmbeddings (Hosted API)"]
            pgv["PGVector Vector Store"]
            llm["LLM Provider (Self/Gemini)"]
        end
        api --> orch
        orch --> rag
    end
    ve --> voyage["Voyage API (Hosted)"]
    pgv --> pg["PostgreSQL + pgvector"]
    llm --> gemini["Gemini API or vLLM LLM"]
```

## Requirements

- **PostgreSQL with pgvector**: The `sfms_rag` database must have the `vector` extension.
- **Embedding API Key**: VoyageAI API key for hosted embeddings.
- **LLM Backend**: Either self-hosted OpenAI-compatible endpoint (e.g. vLLM) or Gemini API key.
- **Redis**: Celery broker and result backend for distributed task queue.
- **NVIDIA GPU**: Needed only when running self-hosted LLM (e.g. Mistral via vLLM).

## Distributed deployment (GPU + API hosts)

For **one standalone Linux VPS** (private Docker network, optional bundled Postgres/Redis/Rabbit), see [docs/DEPLOYMENT-VPS.md](docs/DEPLOYMENT-VPS.md) and `docker-compose.standalone.yml`.

Run **embedding-api** and **rag-worker** on a GPU VPS, and **financial-rag-api** on your application host. Both machines share PostgreSQL and Redis; the worker fetches uploaded PDFs from the API over an internal HTTP endpoint.

See [docs/DEPLOYMENT-DISTRIBUTED.md](docs/DEPLOYMENT-DISTRIBUTED.md), `.env.gpu.example`, and `.env.api.example`.

```bash
# GPU VPS
docker compose -f docker-compose.gpu.yml up -d

# App host
docker compose -f docker-compose.api.yml up -d
```

## Quick Start

```bash
# 1. Start managed mode (Gemini + Voyage embeddings, no local LLM container)
LLM_PROVIDER=gemini docker compose up -d

# 2. Or start self-hosted mode (vLLM LLM + Voyage embeddings)
docker compose --profile self_hosted up -d

# 3. Verify health
curl http://localhost:8001/health

# 4. The API is available at http://localhost:8001
#    Docs at http://localhost:8001/docs
```

## API

- `GET /api/v1/funds/{fundId}/documents` - List indexed documents with status (`processing|ready|failed`)
- `POST /api/v1/funds/{fundId}/documents` - Upload PDF (multipart/form-data, field `file`), returns immediately while ingestion runs in Celery
- `POST /api/v1/funds/{fundId}/query` - Ask a question (body: `question`, optional `context`, `conversationId`, `language`, `useWebSearch`, and web-search fields inside `context` when used)
- `GET /api/v1/agent-card.json` - Machine-readable capability manifest for orchestration and A2A-style discovery (unauthenticated; describes routes, not credentials)

## Configuration

| Variable                 | Description                                                        |
| ------------------------ | ------------------------------------------------------------------ |
| RAG_SERVER_ROUTING_ENABLED | When `true`, infer document-only mode from question keywords if the client did not set `focus` (default: `true`) |
| ETL_NARRATIVE_SEMANTIC_ENABLED | Rank `ai.narrative_documents` by embedding similarity to the question (not only recency) when `ETL_DATABASE_URL` is set |
| ETL_NARRATIVE_FETCH_LIMIT | Max narrative rows to pull from ETL before semantic ranking (default: `24`) |
| ETL_NARRATIVE_SEMANTIC_TOP_K | How many ranked narratives to inject into the prompt (default: `5`) |
| DATABASE_URL             | PostgreSQL connection string for sfms_rag                          |
| ETL_DATABASE_URL         | Optional ETL PostgreSQL connection for structured snapshots and narrative docs |
| LLM_PROVIDER             | `self_hosted` or `gemini`                                          |
| EMBEDDING_PROVIDER       | `voyage`                                                           |
| SELF_HOSTED_LLM_BASE_URL | OpenAI-compatible LLM endpoint (default: http://localhost:8003/v1) |
| SELF_HOSTED_LLM_API_KEY  | API key for self-hosted endpoint                                   |
| RAG_LLM_MODEL            | LLM model for `self_hosted` provider                               |
| GEMINI_API_KEY           | API key for Gemini direct API                                      |
| GEMINI_LLM_MODEL         | Gemini model id (default: gemini-1.5-pro)                          |
| VOYAGE_API_KEY           | VoyageAI API key                                                   |
| VOYAGE_EMBEDDING_MODEL   | Embedding model (default: voyage-large-2-instruct)                 |
| EMBEDDING_DIMENSION      | Vector dimension (default: 1024 for Voyage model)                  |
| RAG_CHUNK_SIZE           | Chunk size in tokens (default: 512)                                |
| RAG_CHUNK_OVERLAP        | Overlap between chunks (default: 50)                               |
| RAG_TOP_K                | Number of chunks to retrieve (default: 5)                          |
| WEB_SEARCH_PROVIDER      | `duckduckgo` (default), `brave`, or `none`                         |
| BRAVE_API_KEY            | Brave Search API subscription token                                |
| BRAVE_SEARCH_COUNTRY     | Brave country code (default: US)                                   |
| BRAVE_SEARCH_LANGUAGE    | Brave content language (default: en)                               |
| BRAVE_UI_LANGUAGE        | Brave UI language (default: en-US)                                 |
| BRAVE_SAFESEARCH         | Brave safe search mode (`strict`, `moderate`, `off`)               |
| BRAVE_INCLUDE_EXTRA_SNIPPETS | Include extra Brave result snippets                           |
| BRAVE_RESULT_FILTERS     | Brave result types to include (default: `web`)                     |
| DUCKDUCKGO_BASE_URL      | DuckDuckGo HTML search URL (default: free provider)                |
| DUCKDUCKGO_SAFESEARCH    | DuckDuckGo safe search mode (`off`, `moderate`, `strict`)          |
| WEB_SEARCH_MAX_RESULTS   | Max web results to include in the prompt                            |
| WEB_SEARCH_TIMEOUT_SECONDS | Timeout for Brave search requests (default: 10)                  |
| WEB_SEARCH_DATE_RESTRICT  | Freshness filter for the selected provider                         |
| WEB_SEARCH_AUTO_FALLBACK  | If true, use web search when local chunks are empty                |
| CELERY_BROKER_URL        | Redis URL for Celery broker (default: redis://localhost:6379/0)    |
| CELERY_RESULT_BACKEND    | Redis URL for Celery results (default: redis://localhost:6379/1)   |
| STORAGE_BASE_PATH        | Local path for PDF files (default: ./data/documents)               |
| JWT_EXPECTED_ISSUER      | Optional issuer validation for gateway-passed JWT                  |
| JWT_EXPECTED_AUDIENCE    | Optional audience validation for gateway-passed JWT                |
| FUND_ADMIN_API_BASE_URL  | Optional gateway base URL (e.g. `http://sfms-api-gateway:8080`); enables `GET /api/admin/funds/{fundId}` with forwarded `Authorization` |
| FUND_ADMIN_API_TIMEOUT_SECONDS | HTTP timeout for fund admin calls (default: 10)              |

## Scaling

### Horizontal Scaling

The service is designed for horizontal scalability:

- **API Layer**: Run multiple FastAPI instances behind the gateway

  ```bash
  docker-compose up -d --scale financial-rag-api=3
  ```

- **Ingestion Workers**: Scale Celery workers independently

  ```bash
  docker-compose up -d --scale rag-worker=5
  ```

- **Self-hosted LLM**: For larger models, use tensor parallelism across GPUs
  ```bash
  # In docker-compose.yml, update vllm-llm command:
  --tensor-parallel-size 2
  ```

### Kubernetes Deployment

For production Kubernetes clusters:

1. Deploy self-hosted LLM only when `LLM_PROVIDER=self_hosted`
2. Use KEDA for auto-scaling Celery workers based on queue depth
3. Configure HPA for FastAPI based on CPU/memory usage
4. Use persistent volumes for PDF storage and HuggingFace model cache

## Provider Modes

| Mode        | LLM                                    | Embeddings   | Infra                                         |
| ----------- | -------------------------------------- | ------------ | --------------------------------------------- |
| Managed     | Gemini API                             | VoyageAI API | No local model containers                     |
| Self-hosted | OpenAI-compatible endpoint (e.g. vLLM) | VoyageAI API | Local `vllm-llm` container (optional profile) |

## Development

```bash
uv run alembic upgrade head

uv run uvicorn app.main:app --host 0.0.0.0 --port 8001 --reload

uv run celery -A app.tasks worker --pool=threads --concurrency=4 --loglevel=info
```
