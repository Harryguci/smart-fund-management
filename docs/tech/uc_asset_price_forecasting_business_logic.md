# Plan: Complete UC1 — Asset Price Forecasting Business Logic

## Context

The Forest feature (`forest` branch) introduced a `PriceForecastingService` with all 5 use-case endpoints, ML model classes, and integration clients already written. For UC1 specifically:
- `EnsembleForecaster` (LSTM + Transformer + vLLM + Prophet) is fully implemented at `app/ml/ensemble_forecaster.py`
- `MarketDataClient` and `SentimentClient` integration clients are complete
- The `PriceForecast` DB model exists
- **The only missing piece:** `forecast.py` returns hardcoded mock data instead of calling these real components

This plan wires everything together so `POST /forecast/price` runs actual ML inference.

---

## Critical Files

| File | Action |
|---|---|
| `modules/AIIntelligence/services/PriceForecastingService/app/schemas/forecast.py` | Update request & response schemas |
| `modules/AIIntelligence/services/PriceForecastingService/app/db/repositories/forecast_repository.py` | **CREATE** (follows `SentimentRepository` pattern) |
| `modules/AIIntelligence/services/PriceForecastingService/app/services/forecast_service.py` | **CREATE** (orchestration layer) |
| `modules/AIIntelligence/services/PriceForecastingService/app/main.py` | Add ensemble model singleton init to lifespan |
| `modules/AIIntelligence/services/PriceForecastingService/app/api/v1/endpoints/forecast.py` | Replace all TODO mocks with real calls |

### Reference files (read-only, follow their patterns)
- `modules/AIIntelligence/services/SentimentAnalysisService/app/services/sentiment_service.py` — service layer pattern
- `modules/AIIntelligence/services/SentimentAnalysisService/app/db/repositories/sentiment_repository.py` — repository pattern
- `modules/AIIntelligence/services/PriceForecastingService/app/ml/ensemble_forecaster.py` — the ML engine to call
- `modules/AIIntelligence/services/PriceForecastingService/app/integrations/market_data_client.py` — data source
- `modules/AIIntelligence/services/PriceForecastingService/app/integrations/sentiment_client.py` — sentiment input

---

## Step-by-Step Implementation

### Step 1 — Fix `forecast.py` Schemas

**File:** `app/schemas/forecast.py`

**`PriceForecastRequest`** — add missing fields the frontend already sends:
```python
class PriceForecastRequest(BaseModel):
    symbol: str
    horizon: int = Field(default=30, ge=1, le=365)  # rename from horizon_days (frontend sends "horizon")
    include_confidence: bool = Field(default=True)
    include_technicals: bool = Field(default=True)  # ADD
    include_sentiment: bool = Field(default=True)   # ADD
    use_ensemble: bool = Field(default=True)         # ADD
```

**`PriceForecastResponse`** — add fields the frontend expects:
```python
class PriceForecastResponse(BaseModel):
    symbol: str
    current_price: float
    predictions: List[PriceForecastPoint]
    model_version: str
    generated_at: str
    confidence_score: float
    models_used: List[str] = Field(default_factory=list)   # ADD
    model_weights: dict = Field(default_factory=dict)       # ADD
```

---

### Step 2 — Create `ForecastRepository`

**New file:** `app/db/repositories/forecast_repository.py`

Follow the exact `SentimentRepository` pattern (async SQLAlchemy, `AsyncSession`).

```python
class ForecastRepository:
    def __init__(self, session: AsyncSession): ...

    async def save_forecast(
        self,
        tenant_id: Optional[str],
        symbol: str,
        current_price: float,
        predictions: List[dict],    # [{date, predicted_price, confidence_lower, confidence_upper}]
        model_version: str,
        confidence_score: float,
        models_used: List[str],
    ) -> PriceForecast: ...         # ORM model from app/db/models/price_forecast.py

    async def get_latest_forecast(
        self, symbol: str, tenant_id: Optional[str] = None
    ) -> Optional[PriceForecast]: ...

    async def get_forecast_history(
        self, symbol: str, limit: int = 10, tenant_id: Optional[str] = None
    ) -> List[PriceForecast]: ...
```

---

### Step 3 — Create `ForecastService`

**New file:** `app/services/forecast_service.py`

Thin orchestration layer. Constructor accepts the `EnsembleForecaster` singleton.

```python
class ForecastService:
    def __init__(self, forecaster: EnsembleForecaster):
        self.forecaster = forecaster
        self.market_client = MarketDataClient()
        self.sentiment_client = SentimentClient()

    async def generate_forecast(
        self,
        symbol: str,
        horizon: int,
        include_confidence: bool,
        include_sentiment: bool,
        use_ensemble: bool,
    ) -> dict:
        # 1. Fetch historical OHLCV
        raw_history = await self.market_client.get_historical_data(symbol, days=365)
        historical_np = self._to_numpy(raw_history)   # shape (N, 5): O,H,L,C,V

        # 2. Optional sentiment
        sentiment_data = None
        if include_sentiment:
            try:
                sentiment_data = await self.sentiment_client.get_ticker_sentiment(symbol, days=7)
            except Exception:
                pass  # degrade gracefully

        # 3. Run ensemble (or single model)
        if use_ensemble and len(historical_np) >= 60:
            result = self.forecaster.forecast(
                symbol=symbol,
                historical_data=historical_np,
                sentiment_data=sentiment_data,
                horizon=horizon,
                include_confidence=include_confidence,
            )
            result["symbol"] = symbol
        else:
            # Prophet-only fallback for short history or single-model mode
            result = self.forecaster._prophet_forecast(historical_np, horizon)
            result["symbol"] = symbol
            result["models_used"] = ["prophet"]

        return result

    def _to_numpy(self, raw_history: dict) -> np.ndarray:
        """Convert MarketDataClient response to (N, 5) OHLCV numpy array."""
        bars = raw_history.get("bars", raw_history.get("points", []))
        rows = []
        for bar in sorted(bars, key=lambda b: b.get("barDate", b.get("tsUtc", ""))):
            rows.append([
                float(bar.get("open", bar.get("lastPrice", 0))),
                float(bar.get("high", bar.get("lastPrice", 0))),
                float(bar.get("low", bar.get("lastPrice", 0))),
                float(bar.get("close", bar.get("lastPrice", 0))),
                float(bar.get("volume", 0)),
            ])
        return np.array(rows) if rows else np.zeros((1, 5))
```

---

### Step 4 — Add Ensemble Singleton to `main.py`

**File:** `app/main.py`

Follow the same `get_model()` singleton pattern used by the FinBERT model:

```python
_ensemble_forecaster: Optional[EnsembleForecaster] = None

def get_ensemble_forecaster() -> EnsembleForecaster:
    global _ensemble_forecaster
    if _ensemble_forecaster is None:
        _ensemble_forecaster = EnsembleForecaster(device=settings.DEVICE)
        _ensemble_forecaster.initialize_models()  # loads LSTM, Transformer, vLLM, Prophet
    return _ensemble_forecaster
```

In the lifespan handler (startup):
```python
try:
    get_ensemble_forecaster()
    logger.info("Ensemble forecaster initialized")
except Exception as e:
    logger.warning(f"Ensemble model init failed (will init on first request): {e}")
```

Add a FastAPI dependency factory:
```python
def get_forecast_service() -> ForecastService:
    forecaster = get_ensemble_forecaster()
    return ForecastService(forecaster=forecaster)
```

---

### Step 5 — Wire `forecast.py` Endpoint

**File:** `app/api/v1/endpoints/forecast.py`

Replace the entire `TODO` block in `POST /forecast/price`:

```python
@router.post("/price", response_model=PriceForecastResponse)
async def forecast_price(
    request: PriceForecastRequest,
    db: AsyncSession = Depends(get_db),
    service: ForecastService = Depends(get_forecast_service),
    tenant_id: Optional[str] = Query(None),
):
    result = await service.generate_forecast(
        symbol=request.symbol,
        horizon=request.horizon,
        include_confidence=request.include_confidence,
        include_sentiment=request.include_sentiment,
        use_ensemble=request.use_ensemble,
    )

    # Persist to DB
    repo = ForecastRepository(session=db)
    await repo.save_forecast(
        tenant_id=tenant_id,
        symbol=request.symbol,
        current_price=result["current_price"],
        predictions=result["predictions"],
        model_version=result.get("model_version", "ensemble-v1.0.0"),
        confidence_score=result.get("confidence_score", 0.7),
        models_used=result.get("models_used", []),
    )

    return PriceForecastResponse(
        symbol=result["symbol"],
        current_price=result["current_price"],
        predictions=[PriceForecastPoint(**p) for p in result["predictions"]],
        model_version=result.get("model_version", "ensemble-v1.0.0"),
        generated_at=result.get("generated_at", datetime.utcnow().isoformat()),
        confidence_score=result.get("confidence_score", 0.7),
        models_used=result.get("models_used", []),
        model_weights=result.get("model_weights", {}),
    )
```

Replace the two history/latest endpoints to use `ForecastRepository`:

```python
@router.get("/price/{symbol}/history")
async def get_forecast_history(symbol, days=30, db=Depends(get_db), tenant_id=None):
    repo = ForecastRepository(session=db)
    records = await repo.get_forecast_history(symbol, limit=days, tenant_id=tenant_id)
    return {"symbol": symbol, "history": [r.to_dict() for r in records]}

@router.get("/price/{symbol}/latest")
async def get_latest_forecast(symbol, db=Depends(get_db), tenant_id=None):
    repo = ForecastRepository(session=db)
    record = await repo.get_latest_forecast(symbol, tenant_id=tenant_id)
    if not record:
        raise HTTPException(status_code=404, detail=f"No forecast for {symbol}")
    return record.to_dict()
```

---

## Key Design Decisions

| Decision | Rationale |
|---|---|
| **Prophet always runs** (EnsembleForecaster._prophet_forecast) | No pre-training needed; guarantees a non-empty response even if LSTM weights are absent |
| **LSTM/Transformer degrade gracefully** | `initialize_models()` already wraps each model in try/except; missing weights ≠ crash |
| **Sentiment is optional** (`include_sentiment=True` but errors caught) | SentimentAnalysisService may not be running in all dev environments |
| **`horizon` not `horizon_days`** | Matches the frontend API client (`price-forecasting.ts`) |
| **Persist every forecast** | Enables the `/history` and `/latest` endpoints that the frontend already queries |
| **No Celery task for basic UC1** | Synchronous inference is acceptable for the 30-day horizon; background tasks are a P2 optimization |

---

## Verification

### 1. Unit: schemas compile
```bash
cd modules/AIIntelligence/services/PriceForecastingService
python -c "from app.schemas.forecast import PriceForecastRequest, PriceForecastResponse; print('OK')"
```

### 2. Unit: ForecastService mock run
```bash
python -c "
from app.ml.ensemble_forecaster import EnsembleForecaster
import numpy as np
f = EnsembleForecaster()
result = f._prophet_forecast(np.random.rand(120, 5) + 100, 30)
print('prophet predictions:', len(result['predictions']))
"
```

### 3. Integration: API end-to-end
```bash
# Start service
docker-compose up -d
# POST forecast
curl -X POST http://localhost:8005/api/v1/forecast/price \
  -H "Content-Type: application/json" \
  -d '{"symbol":"AAPL","horizon":30,"include_sentiment":false,"use_ensemble":true}'
# Verify non-mock response: current_price ≠ 150.00, models_used is non-empty
```

### 4. Frontend end-to-end
- Open `http://localhost:3000` → Forest Dashboard → Price Forecast tab
- Confidence score should show a real percentage (not always 75%)
- `Models: Ensemble (...)` status line should list actual model names
- Chart should render with data points

### 5. History endpoint
```bash
curl http://localhost:8005/api/v1/forecast/price/AAPL/history
# Should return at least 1 record after step 3
curl http://localhost:8005/api/v1/forecast/price/AAPL/latest
# Should return the most recent forecast
```
