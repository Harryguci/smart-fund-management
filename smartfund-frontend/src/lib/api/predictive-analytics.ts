import { apiRequest } from "@/lib/api/http";
import { getApiBaseUrl } from "@/lib/api/base-url";
import { ApiError } from "@/lib/api/errors";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";

export type ForecastHorizonTier = "short" | "medium" | "long";
const AI_REQUEST_TIMEOUT_MS = 30 * 60 * 1000;

// ─────────────────────────────────────────────
//  Price Forecast
// ─────────────────────────────────────────────

export type PriceForecastPoint = {
  timestamp: string;
  predicted_price: number;
  confidence_lower?: number;
  confidence_upper?: number;
  actual_price?: number;
};

export type ForecastChartPoint = {
  timestamp: string;
  predicted_price: number;
  confidence_lower?: number | null;
  confidence_upper?: number | null;
  actual_price?: number | null;
};

export type PriceForecastResponse = {
  symbol: string;
  generated_at: string;
  horizon_days: number;
  horizon_tier?: ForecastHorizonTier | null;
  current_price: number;
  points: PriceForecastPoint[];
  model_version: string;
  confidence_level: number;
  chart_data?: ForecastChartPoint[];
  chart_path?: string | null;
  chart_paths?: string[];
};

export type HorizonSummaryRow = {
  tier: ForecastHorizonTier;
  horizon_days: number;
  target_price?: number | null;
  change_pct?: number | null;
  confidence_level?: number | null;
  model_version?: string | null;
};

export type MultiHorizonForecastResponse = {
  symbol: string;
  generated_at: string;
  tiers: Record<ForecastHorizonTier, PriceForecastResponse>;
  summary: HorizonSummaryRow[];
  compare_chart_path?: string | null;
  compare_chart_data?: Record<string, unknown> | null;
};

export type ForecastByTierMetadata = {
  horizon_days: number;
  current_price: number;
  model_version: string;
  confidence_level: number;
  target_price?: number | null;
  change_pct?: number | null;
};

export type AnalysisReportMetadata = {
  sentiment_score?: number | null;
  rsi?: number | null;
  model_version?: string;
  llm_provider?: string;
  chart_paths?: string[];
  chart_paths_by_tier?: Partial<Record<ForecastHorizonTier, string>>;
  chart_data_by_tier?: Partial<Record<ForecastHorizonTier, unknown>>;
  forecasts_by_tier?: Partial<Record<ForecastHorizonTier, ForecastByTierMetadata>>;
  horizon_summary_table?: HorizonSummaryRow[];
  compare_chart_path?: string | null;
  compare_chart_data?: Record<string, unknown> | null;
};

/**
 * Fetch price forecast trajectory and confidence intervals.
 * Routes through Gateway to PredictiveAnalyticsService.
 * Supports model_type: "transformer-tft", "boosting", "sarima", "statistical", or auto.
 */
export async function getPriceForecast(
  symbol: string,
  accessToken: string,
  params: {
    horizon_days?: number;
    horizon_tier?: ForecastHorizonTier;
    include_confidence?: boolean;
    model_type?: string;
    force_refresh?: boolean;
  } = {},
): Promise<PriceForecastResponse> {
  const search = new URLSearchParams();
  if (params.horizon_tier) search.set("horizon_tier", params.horizon_tier);
  if (params.horizon_days)
    search.set("horizon_days", String(params.horizon_days));
  if (params.include_confidence !== undefined)
    search.set("include_confidence", String(params.include_confidence));
  if (params.model_type) search.set("model_type", params.model_type);
  if (params.force_refresh) search.set("force_refresh", "true");

  const path = `/api/predictive/api/v1/price/forecast/${encodeURIComponent(symbol)}?${search.toString()}`;
  return apiRequest<PriceForecastResponse>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

/**
 * Fetch short/medium/long horizon forecasts in one request.
 */
export async function getMultiHorizonForecast(
  symbol: string,
  accessToken: string,
  params: { force_refresh?: boolean } = {},
): Promise<MultiHorizonForecastResponse> {
  const search = new URLSearchParams();
  if (params.force_refresh) search.set("force_refresh", "true");

  const path = `/api/predictive/api/v1/price/forecast/${encodeURIComponent(symbol)}/multi?${search.toString()}`;
  return apiRequest<MultiHorizonForecastResponse>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

/**
 * Get list of available forecast model types.
 */
export async function getAvailableForecastModels(
  accessToken: string,
): Promise<string[]> {
  const path = "/api/predictive/api/v1/price/forecast/models/available";
  return apiRequest<string[]>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

/**
 * Export forecast data as CSV (returns raw CSV text).
 */
export async function exportForecastCsv(
  symbol: string,
  accessToken: string,
  params: { horizon_days?: number; model_type?: string } = {},
): Promise<string> {
  const search = new URLSearchParams();
  if (params.horizon_days)
    search.set("horizon_days", String(params.horizon_days));
  if (params.model_type) search.set("model_type", params.model_type);
  search.set("format", "csv");

  const path = `/api/predictive/api/v1/price/forecast/${encodeURIComponent(symbol)}/export?${search.toString()}`;
  return apiRequest<string>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

// ─────────────────────────────────────────────
//  Analysis Reports
// ─────────────────────────────────────────────

export type AnalysisReportResponse = {
  symbol: string;
  generated_at: string;
  content: string;
  metadata?: AnalysisReportMetadata;
  forecast_id?: number;
  file_path?: string | null;
  status?: string;
};

export type AnalysisReportSummaryItem = {
  symbol: string;
  generated_at: string;
  status: string;
  has_file: boolean;
  report_id: number;
};

export type AnalysisTriggerRequest = {
  symbols: string[];
  force_regenerate?: boolean;
};

export type AnalysisTriggerResponse = {
  symbols_requested: string[];
  completed: number;
  failed: number;
  skipped: number;
  total: number;
};

export type AnalysisSchedulerSettings = {
  enabled: boolean;
  cron_expression: string;
  symbol_filter: string[];
  last_run_at?: string | null;
  updated_at: string;
};

export type AnalysisSchedulerSettingsRequest = {
  enabled?: boolean;
  cron_expression?: string;
  symbol_filter?: string[];
};

/**
 * Fetch the latest AI-generated investment report for a ticker.
 */
export async function getAIAnalysisReport(
  symbol: string,
  accessToken: string,
): Promise<AnalysisReportResponse | null> {
  const path = `/api/predictive/api/v1/analysis/${encodeURIComponent(symbol)}`;
  try {
    return await apiRequest<AnalysisReportResponse>(path, {
      accessToken,
      timeoutMs: AI_REQUEST_TIMEOUT_MS,
    });
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null;
    }
    throw error;
  }
}

/**
 * Get the download URL for a DOCX report.
 */
export function getAnalysisReportDocxUrl(symbol: string): string {
  return `/api/predictive/api/v1/analysis/${encodeURIComponent(symbol)}?format=docx`;
}

/**
 * Download the DOCX analysis report as a blob using authenticated fetch.
 */
export async function downloadAnalysisReportDocx(
  symbol: string,
  accessToken: string,
): Promise<Blob> {
  const baseUrl = getApiBaseUrl();
  const correlationId = globalThis.crypto?.randomUUID?.() ?? `cid-${Date.now()}`;
  const path = `/api/predictive/api/v1/analysis/${encodeURIComponent(symbol)}?format=docx`;
  const response = await fetch(`${baseUrl}${path}`, {
    method: "GET",
    headers: buildApiFetchHeaders(baseUrl, {
      "X-Correlation-Id": correlationId,
      Authorization: `Bearer ${accessToken}`,
    }),
    signal: AbortSignal.timeout(AI_REQUEST_TIMEOUT_MS),
    cache: "no-store",
  });

  if (!response.ok) {
    const message = await response.text().catch(() => "");
    throw new Error(message || `Failed to download analysis report (${response.status})`);
  }

  return response.blob();
}

/**
 * List all analysis reports with optional filters.
 */
export async function listAnalysisReports(
  accessToken: string,
  params: { symbol?: string; status?: string } = {},
): Promise<AnalysisReportSummaryItem[]> {
  const search = new URLSearchParams();
  if (params.symbol) search.set("symbol", params.symbol);
  if (params.status) search.set("status", params.status);
  const path = `/api/predictive/api/v1/analysis/?${search.toString()}`;
  return apiRequest<AnalysisReportSummaryItem[]>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

/**
 * Manually trigger analysis report generation.
 */
export async function triggerAnalysisReport(
  request: AnalysisTriggerRequest,
  accessToken: string,
): Promise<AnalysisTriggerResponse> {
  const path = `/api/predictive/api/v1/analysis/trigger`;
  return apiRequest<AnalysisTriggerResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

/**
 * Get current analysis scheduler settings.
 */
export async function getAnalysisSchedulerSettings(
  accessToken: string,
): Promise<AnalysisSchedulerSettings> {
  const path = `/api/predictive/api/v1/analysis/settings`;
  return apiRequest<AnalysisSchedulerSettings>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

/**
 * Update analysis scheduler settings.
 */
export async function updateAnalysisSchedulerSettings(
  request: AnalysisSchedulerSettingsRequest,
  accessToken: string,
): Promise<AnalysisSchedulerSettings> {
  const path = `/api/predictive/api/v1/analysis/settings`;
  return apiRequest<AnalysisSchedulerSettings>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}
