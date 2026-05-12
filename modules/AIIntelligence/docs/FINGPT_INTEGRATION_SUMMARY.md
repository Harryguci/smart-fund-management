# FinGPT Integration Summary

**Scope**: FinGPT research review and SmartFund integration plan  
**Date**: 2026-05-12

## Executive View

FinGPT is a finance-specific large language model project from the AI4Finance Foundation.
It is best treated as a **specialized intelligence layer** for SmartFund rather than a
replacement for the numeric forecasting stack.

In SmartFund, FinGPT fits well in two places:

- Sentiment and news interpretation.
- Narrative report generation for forecasts and analysis.

It does **not** replace the existing boosting / TFT / SARIMA forecast models. Those models
remain the right choice for numeric prediction, confidence intervals, and chart generation.

## What FinGPT Contributes

Based on the upstream project:

- Finance-specific sentiment analysis.
- Financial headline / news understanding.
- Financial Q&A and retrieval-oriented reasoning.
- Robo-advisor style explanations.
- A forecaster demo that combines ticker, news lookback, and fundamentals.

Upstream reference:

- FinGPT repository: [AI4Finance-Foundation/FinGPT](https://github.com/AI4Finance-Foundation/FinGPT)

## SmartFund Integration Points

### 1. SentimentAnalysisService

FinGPT was integrated as an **optional sentiment provider**.

Implemented behavior:

- `MODEL_PROVIDER=finbert` keeps the existing FinBERT path.
- `MODEL_PROVIDER=fingpt` loads a FinGPT checkpoint if configured.
- If the FinGPT load or inference path fails, the service falls back to FinBERT.
- The sentiment API still returns the same response shape, so existing clients continue to work.

Relevant files:

- [fingpt_model.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/ml/fingpt_model.py)
- [finbert_model.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/ml/finbert_model.py)
- [config.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/core/config.py)
- [sentiment.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/api/v1/endpoints/sentiment.py)

### 2. PredictiveAnalyticsService

FinGPT was integrated as an **LLM provider option** for narrative reports.

Implemented behavior:

- `LLM_PROVIDER=gemini` keeps the existing Gemini report path.
- `LLM_PROVIDER=fingpt` calls an OpenAI-compatible FinGPT endpoint.
- If FinGPT is unavailable, the service falls back to the existing mock / Gemini-style path.
- Report metadata now records which LLM provider generated the narrative.

Relevant files:

- [analysis_agent.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/PredictiveAnalyticsService/app/services/analysis_agent.py)
- [docx_generator.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/PredictiveAnalyticsService/app/services/docx_generator.py)
- [config.py](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/PredictiveAnalyticsService/app/core/config.py)

### 3. Frontend Visibility

The UI now shows the active sentiment provider more clearly:

- The sentiment card labels the provider as FinGPT or FinBERT instead of only showing a raw backend string.
- The sentiment page copy is model-agnostic and reflects that the backend may use either provider.

Relevant files:

- [ticker-sentiment-card.tsx](C:/Users/Admin/source/repos/SmartFund/smartfund-frontend/src/features/sentiment/components/ticker-sentiment-card.tsx)
- [admin sentiment page](C:/Users/Admin/source/repos/SmartFund/smartfund-frontend/src/app/(admin)/admin/ai/sentiment/page.tsx)
- [protected sentiment page](C:/Users/Admin/source/repos/SmartFund/smartfund-frontend/src/app/(protected)/sentiment/page.tsx)

## Why This Is the Right Split

FinGPT is strong at language understanding, finance terminology, and narrative synthesis.
SmartFund already has dedicated numeric forecasting services:

- Boosting models for tabular features.
- TFT / transformer forecasting for sequence context.
- SARIMA and statistical fallbacks.
- Chart rendering and report generation.

That means the best architecture is:

- Tree / sequence models for numbers.
- FinGPT for sentiment, explanation, and report text.
- Gemini as a secondary optional LLM path where configured.

## Operational Notes

- FinGPT should be served behind an OpenAI-compatible endpoint, such as vLLM or TGI.
- The sentiment service uses a direct Hugging Face model load.
- The predictive analysis service uses an HTTP LLM call for narrative generation.
- Both paths keep their existing fallback behavior to reduce operational risk.

## Configuration Summary

### SentimentAnalysisService

- `MODEL_PROVIDER=finbert|fingpt`
- `MODEL_NAME`
- `FINGPT_MODEL_NAME`
- `FINGPT_MAX_NEW_TOKENS`
- `FINGPT_TEMPERATURE`

### PredictiveAnalyticsService

- `LLM_PROVIDER=gemini|openai|fingpt`
- `GEMINI_API_KEY`
- `FINGPT_LLM_BASE_URL`
- `FINGPT_LLM_API_KEY`
- `FINGPT_LLM_MODEL`

## Remaining Caveats

- FinGPT is research-oriented, so checkpoint choice matters.
- Some FinGPT checkpoints may prefer generation-style prompting instead of direct classification.
- The project should continue to rely on explicit numeric forecasting models for price output.
- FinGPT is best used for enrichment, not as the only source of truth for trading decisions.

## Practical Recommendation

Use FinGPT in production as:

- A finance-specific sentiment engine.
- A narrative analysis engine for reports.
- A commentary layer on top of existing forecast outputs.

Keep the current model stack for:

- Price prediction.
- Confidence intervals.
- Chart generation.
- Backtesting and stress tests.

