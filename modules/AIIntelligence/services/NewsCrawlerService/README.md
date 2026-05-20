# NewsCrawlerService

Vietnamese financial news crawler for the **SmartFund AI Intelligence** platform.

Crawls stock market news from **cafef.vn**, extracts Vietnamese stock tickers,
persists articles to PostgreSQL and/or JSON files, and exposes a REST API
consumed by the `SentimentAnalysisService`.

---

## Architecture

```
cafef.vn ──HTTP──▶ CafeFScraper ──▶ CrawlOrchestrator (async pool)
                                          │
                          ┌───────────────┼────────────────┐
                          ▼               ▼                 ▼
                    PostgreSQL       JSON files        FastAPI REST API
                    crawled_articles ./data/articles/  ← SentimentAnalysisService
```

## Quick Start (File-Only Mode — No DB Required)

```bash
cd modules/AIIntelligence/services/NewsCrawlerService

# 1. Install deps
pip install poetry
poetry install

# 2. Copy and edit .env
cp .env.example .env
# DB line is commented out by default — file-only mode

# 3. Run
poetry run python -m app.main
# or
poetry run uvicorn app.main:app --port 8007 --reload
```

The service starts, runs an immediate crawl, then repeats every 5 minutes.
Articles are saved to `./data/articles/YYYY/MM/DD/<slug>.json`.

## Quick Start (With PostgreSQL)

```bash
# Uncomment DATABASE_URL in .env
DATABASE_URL=postgresql+asyncpg://postgres:password@localhost:5432/smartfund_crawler

# Start with Docker Compose (includes Postgres; image from Docker Hub by default)
docker compose pull && docker compose up -d
```

## API Reference

| Method | Path | Description |
|--------|------|-------------|
| `GET` | `/health` | Service health + scheduler status |
| `GET` | `/api/v1/articles/changes` | **ETL incremental sync** — keyset pagination on `(crawled_at, id)`, no total COUNT |
| `GET` | `/api/v1/articles` | Paginated article list with filters |
| `GET` | `/api/v1/articles/by-ticker/{ticker}` | Articles for a specific ticker |
| `GET` | `/api/v1/articles/search?q=keyword` | Full-text keyword search |
| `GET` | `/api/v1/articles/{id}` | Single article detail |
| `GET` | `/api/v1/crawl-jobs` | List recent crawl job records |
| `POST` | `/api/v1/crawl-jobs` | Trigger manual crawl |
| `GET` | `/api/v1/crawl-jobs/status` | Scheduler status + last job |

Interactive docs: http://localhost:8007/docs

## Configuration

All settings are in `.env` (see `.env.example` for full reference):

| Variable | Default | Description |
|----------|---------|-------------|
| `CAFEF_SECTIONS` | `/thi-truong-chung-khoan.chn,...` | Sections to crawl |
| `CRAWL_INTERVAL_SECONDS` | `300` | Crawl interval (seconds) |
| `CRAWL_WORKERS` | `4` | Concurrent article workers |
| `CRAWL_MAX_PAGES` | `3` | Listing pages per section per cycle |
| `CRAWL_REQUEST_DELAY_SECONDS` | `1.0` | Polite delay between requests |
| `ENABLE_FILE_STORAGE` | `true` | Save articles as JSON files |
| `FILE_STORAGE_PATH` | `./data/articles` | JSON file base directory |
| `DATABASE_URL` | `(none)` | PostgreSQL connection string |

## Integration with ETL and SentimentAnalysisService

`NewsCrawlerService` is the **ingestion** tier for CafeF/VNEconomy articles. **`ETLPipelineService`** pulls new rows via **`GET /api/v1/articles/changes`** (keyset on `crawled_at`, `id`; composite index `ix_crawled_articles_crawled_at_id`) and materializes **`SmartFund_ETL.etl_news_articles`**.

**Downstream AI services** (including **SentimentAnalysisService**) read **`SmartFund_ETL`**, not this service directly.

Query params for ETL sync:

| Param | Description |
|-------|-------------|
| `after_crawled_at` | ISO timestamp — return rows strictly after this `crawled_at` |
| `after_id` | UUID tie-breaker when `crawled_at` matches |
| `limit` | Page size (1–200, default 200) |

Response: `{ "limit", "has_more", "items" }` — no `total` field (avoids full-table COUNT).

## Running Tests

```bash
poetry run pytest tests/ -v
```

## Desktop Dashboard UI

A modern desktop dashboard is available to monitor crawl progress and view news history.

**Requirements:**
- Install `flet` and `sqlalchemy` (if not already installed)
- Configure `DATABASE_URL` in `.env`

**Run the UI:**
```bash
poetry run python -m app.ui.dashboard
```

The UI allows you to:
- **Monitor Progress**: View real-time status of crawl jobs, pages scanned, and articles found.
- **View History**: Browse all crawled articles in a searchable list.
- **Detail View**: Read article content and directly open source URLs in your browser.
