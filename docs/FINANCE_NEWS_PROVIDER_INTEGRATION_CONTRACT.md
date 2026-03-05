# Finance news provider integration contract (ProviderSystem → SentimentAnalysisService)

This document defines the **expected REST contract** between a future finance-news provider system (“ProviderSystem”) and SmartFund’s `SentimentAnalysisService`.

## Goal (Phase 1)

- `SentimentAnalysisService` fetches **recent news** for a ticker (e.g. `AAPL`) from ProviderSystem via REST polling.\n- Returned articles are mapped into the existing `NewsArticle` schema:\n  - `modules/AIIntelligence/services/SentimentAnalysisService/app/schemas/news.py`\n\nThese articles are then used as input for FinBERT sentiment inference.

## ProviderSystem endpoints (expected)

ProviderSystem should expose at least one of these patterns.

### Option A (preferred): Batch ticker news

`GET /v1/news/by-tickers?tickers=AAPL,MSFT&from=...&to=...&limit=50`

- **Query params**:\n  - `tickers`: comma-separated list\n  - `from`, `to`: ISO 8601 UTC timestamps (optional)\n  - `limit`: max articles per ticker (optional)\n- **Response**: JSON array of articles, each containing a `ticker` field (or tag list).

### Option B: Single ticker news

`GET /v1/news/by-ticker/{ticker}?from=...&to=...&limit=50`

### Option C: General news search (optional)

`GET /v1/news/search?q=stock%20market&from=...&to=...&limit=50`

## Authentication (expected)

Phase 1 supports:\n- API key header: `X-API-Key: <key>` (default)\n- or `Authorization: Bearer <token>`\n\nConfigured via environment variables in `SentimentAnalysisService`.

## ProviderSystem response schema (example)

Minimal required fields:\n- `title`\n- `url`\n- `published_at` (ISO8601)\n- `source`\n\nOptional:\n- `summary` or `content`\n- `author`\n- `ticker` or `tickers[]`\n- `relevance_score` (0..1)\n- `language`\n\nExample item:

```json
{
  "title": "Apple reports Q4 earnings beat",
  "url": "https://example.com/apple-earnings",
  "summary": "Apple beat expectations on revenue...",
  "source": "Reuters",
  "author": "Jane Doe",
  "published_at": "2026-03-05T12:00:00Z",
  "ticker": "AAPL",
  "relevance_score": 0.93,
  "language": "en"
}
```

## Mapping to SmartFund `NewsArticle`

SmartFund schema:\n- `title` ← provider `title`\n- `url` ← provider `url`\n- `content` ← provider `content` (optional)\n- `summary` ← provider `summary` or `description`\n- `source` ← provider `source` or `publisher`\n- `author` ← provider `author` (optional)\n- `published_at` ← provider `published_at`\n- `ticker` ← request ticker OR provider `ticker`/first in `tickers[]`\n- `relevance_score` ← provider `relevance_score` (optional)\n- `language` ← provider `language` (default `en`)\n\n## Error handling expectations\n\nProviderSystem should return:\n- `401/403` for auth errors\n- `429` for rate limiting\n- `5xx` for transient faults\n\nSmartFund behavior:\n- Retry/backoff on `429/5xx`\n- Fail soft (return empty list) if provider unavailable (sentiment endpoint returns 400 only when **no news** exists in the lookback window)\n\n## Configuration keys (SentimentAnalysisService)\n\n- `PROVIDER_SYSTEM_BASE_URL`\n- `PROVIDER_SYSTEM_API_KEY`\n- `PROVIDER_SYSTEM_TIMEOUT_SECONDS`\n- `PROVIDER_SYSTEM_RATE_LIMIT_RPM`\n- `PROVIDER_SYSTEM_MAX_SYMBOLS_PER_REQUEST`\n- `PROVIDER_SYSTEM_NEWS_MODE` (`ticker` vs `batch` if both exist)\n+
