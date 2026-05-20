# Distributed deployment (GPU + API hosts)

For a **single standalone VPS** (no shared `sfms-network`), see [DEPLOYMENT-VPS.md](DEPLOYMENT-VPS.md).

Split the Financial RAG stack across two machines:

| Host | Services | Role |
|------|----------|------|
| **GPU VPS** | `embedding-api`, `rag-worker` | BAAI/bge-m3 embeddings + PDF ingestion |
| **App host** | `financial-rag-api` | HTTP API, query-time embeddings, document uploads |

## Architecture

```mermaid
flowchart LR
  subgraph AppHost["App host"]
    GW[API Gateway]
    API[financial-rag-api :8001]
    VOL[(rag-documents volume)]
    API --> VOL
  end

  subgraph GPU["GPU VPS"]
    TEI[embedding-api :8003]
    W[rag-worker]
    W --> TEI
  end

  subgraph Shared["Shared infrastructure"]
    PG[(PostgreSQL sfms_rag)]
    RD[(Redis Celery)]
  end

  GW --> API
  API -->|query embeddings| TEI
  API -->|Celery tasks| RD
  W -->|consume tasks| RD
  W -->|fetch PDF| API
  W -->|embed chunks| TEI
  API --> PG
  W --> PG
```

## Shared dependencies (both hosts)

1. **PostgreSQL** (`DATABASE_URL`) — same `sfms_rag` database; vectors must use the same `EMBEDDING_DIMENSION` (1024 for `BAAI/bge-m3`).
2. **Redis** (`CELERY_BROKER_URL`, `CELERY_RESULT_BACKEND`) — API enqueues `ingest_document` tasks; workers on the GPU host consume them.
3. **Embedding model** — both API (query) and worker (ingestion) must use `EMBEDDING_PROVIDER=self_hosted` with the **same** model and dimension. The API calls the GPU host TEI URL; the worker calls local `http://embedding-api:80/v1`.

## Document storage (split hosts)

Uploads are written on the **API host** disk. Workers on the GPU host fetch PDFs over HTTP:

- API: set `RAG_INTERNAL_SERVICE_KEY`
- Worker: set `RAG_INTERNAL_API_BASE_URL` (e.g. `http://10.0.0.5:8001`) and the **same** `RAG_INTERNAL_SERVICE_KEY`

Firewall: allow GPU host → API host on port `8001` only.

Alternative: mount the same NFS path on both hosts at `STORAGE_BASE_PATH` and omit `RAG_INTERNAL_API_BASE_URL` on the worker.

## Network / firewall

| From | To | Port | Purpose |
|------|-----|------|---------|
| App host | GPU VPS | 8003 | Query-time embeddings (TEI) |
| GPU VPS | App host | 8001 | Internal PDF fetch + optional health |
| Both | Postgres | 5432 | RAG DB |
| Both | Redis | 6379 | Celery |
| Gateway | App host | 8001 | RAG HTTP routes |

Restrict TEI (`8003`) to the app host IP. Do not expose TEI to the public internet without a reverse proxy and auth.

## Deploy commands

### GPU VPS

```bash
cp .env.gpu.example .env
# edit DATABASE_URL, CELERY_*, RAG_INTERNAL_*, etc.

docker compose -f docker-compose.gpu.yml up -d
curl -f http://localhost:8003/health
```

### App host

```bash
cp .env.api.example .env
# set SELF_HOSTED_EMBEDDING_BASE_URL=http://<gpu-ip>:8003/v1

docker compose -f docker-compose.api.yml up -d
curl -f http://localhost:8001/health/ready
```

### Gateway

Point `financial-rag-service-cluster` at the app host, e.g. in `gateway/appsettings.json`:

```json
"financial-rag-service": {
  "Address": "http://<api-host>:8001/"
}
```

## Local all-in-one (development)

Use the default `docker-compose.yml` on a single machine with Docker network `sfms-network`.

## Readiness checks

- `GET /health` — liveness (API may start before remote TEI is up)
- `GET /health/ready` — requires DB config, provider config, and successful embedding probe when `EMBEDDING_PROVIDER=self_hosted`

If the GPU host is down, `/health/ready` reports `ai.startup:not_ready` until TEI is reachable (up to `AI_STARTUP_MAX_WAIT_SECONDS`, default 180s).
