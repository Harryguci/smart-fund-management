# Financial RAG & Predictive Analytics API Contracts

This document defines the HTTP contracts between the SmartFund frontend and the AIIntelligence services for **FinancialRAGService** and **PredictiveAnalyticsService**.

All endpoints are exposed through the main YARP gateway and secured with JWTs issued by `IdentityService`.

## Common Conventions

- Base paths:
  - Financial RAG: `/api/rag/v1/*`
  - Predictive analytics: `/api/analytics/v1/*`
- Auth:
  - `Authorization: Bearer <access_token>`
- Responses:
  - JSON

---

## FinancialRAGService

### POST `/api/rag/v1/funds/{fundId}/query`

Answer a natural language question using indexed documents for a specific fund.

**Path parameters**

- `fundId` (string) – identifier of the fund.

**Request body**

```json
{
  "question": "string",
  "useWebSearch": false,
  "webSearchFreshness": "d30",
  "filters": {
    "docTypes": ["prospectus", "policy"],
    "fromDate": "2024-01-01",
    "toDate": "2024-12-31"
  }
}
```

All properties in `filters` are optional.

**Response body**

```json
{
  "answer": "string",
  "confidence": 0.87,
  "sources": [
    {
      "documentId": "doc-123",
      "title": "Fund Prospectus 2024",
      "page": 12,
      "snippet": "Text excerpt explaining the relevant policy...",
      "sourceType": "document"
    }
  ]
}
```

If `useWebSearch` is `true`, the service can also return `sourceType: "web"` entries with `url`, `displayUrl`, and `publishedAt` fields for recent external citations.

### GET `/api/rag/v1/funds/{fundId}/documents`

List documents that have been indexed for a specific fund.

**Path parameters**

- `fundId` (string)

**Response body**

```json
{
  "documents": [
    {
      "documentId": "doc-123",
      "title": "Fund Prospectus 2024",
      "uploadedAt": "2025-01-01T10:00:00Z",
      "docType": "prospectus"
    }
  ]
}
```

---

## PredictiveAnalyticsService

### GET `/api/analytics/v1/flows/forecast?fundId={id}&horizonDays={n}`

Return a time series of expected net flows for a fund.

**Query parameters**

- `fundId` (string, required)
- `horizonDays` (integer, required) – forecast horizon in days.

**Response body**

```json
{
  "fundId": "FUND-001",
  "horizonDays": 30,
  "points": [
    {
      "timestamp": "2025-05-01T00:00:00Z",
      "expectedNetFlow": 100000.0,
      "p10": -50000.0,
      "p90": 250000.0
    }
  ]
}
```

### GET `/api/analytics/v1/flows/liquidity-alerts?fundId={id}`

Return current liquidity-related alerts for a fund.

**Query parameters**

- `fundId` (string, required)

**Response body**

```json
{
  "alerts": [
    {
      "id": "alert-1",
      "level": "critical",
      "title": "High probability of large net outflows",
      "description": "Projected 30-day net outflows exceed 15% of AUM in the 90th percentile scenario.",
      "createdAt": "2025-05-01T09:00:00Z"
    }
  ]
}
```

---

## Notes for Implementers

- These contracts are designed to support the finance-specialist admin console:
  - Fund-level RAG panels on `/admin/funds` and `/admin/risk`.
  - Flows forecast and liquidity alerts on `/admin/flows` and `/admin`.
- Any backward-incompatible changes to these endpoints should be coordinated with the frontend team.

