import { apiRequest } from "@/lib/api/http";

export type PriceForecastPoint = {
  timestamp: string;
  predicted_price: number;
  confidence_lower?: number;
  confidence_upper?: number;
};

export type PriceForecastResponse = {
  symbol: string;
  generated_at: string;
  horizon_days: number;
  current_price: number;
  points: PriceForecastPoint[];
  model_version: string;
  confidence_level: number;
};

/**
 * Fetch price forecast trajectory and confidence intervals.
 * Routes through Gateway to PredictiveAnalyticsService.
 */
export async function getPriceForecast(
  symbol: string,
  accessToken: string,
  params: { horizon_days?: number; include_confidence?: boolean } = {},
): Promise<PriceForecastResponse> {
  const search = new URLSearchParams();
  if (params.horizon_days)
    search.set("horizon_days", String(params.horizon_days));
  if (params.include_confidence !== undefined)
    search.set("include_confidence", String(params.include_confidence));

  const path = `/api/predictive/api/v1/price/forecast/${encodeURIComponent(symbol)}?${search.toString()}`;

  return apiRequest<PriceForecastResponse>(path, { accessToken });
}

export type AnalysisReportResponse = {
  symbol: string;
  generated_at: string;
  content: string;
  metadata?: Record<string, unknown>;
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
 * Reports are pre-generated on a schedule - no on-the-fly generation.
 */
export async function getAIAnalysisReport(
  symbol: string,
  accessToken: string,
): Promise<AnalysisReportResponse> {
  const path = `/api/predictive/api/v1/analysis/${encodeURIComponent(symbol)}`;
  return apiRequest<AnalysisReportResponse>(path, { accessToken });
}

/**
 * Get the download URL for a DOCX report.
 */
export function getAnalysisReportDocxUrl(symbol: string): string {
  return `/api/predictive/api/v1/analysis/${encodeURIComponent(symbol)}?format=docx`;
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
  return apiRequest<AnalysisReportSummaryItem[]>(path, { accessToken });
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
  });
}

/**
 * Get current analysis scheduler settings.
 */
export async function getAnalysisSchedulerSettings(
  accessToken: string,
): Promise<AnalysisSchedulerSettings> {
  const path = `/api/predictive/api/v1/analysis/settings`;
  return apiRequest<AnalysisSchedulerSettings>(path, { accessToken });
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
  });
}
