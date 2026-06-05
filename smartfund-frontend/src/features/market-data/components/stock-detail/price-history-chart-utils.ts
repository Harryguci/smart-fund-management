import type { ForecastHistoryRecord, PriceForecastResponse } from "@/lib/api/price-forecasting";

export type ChartPoint = {
  dateLabel: string;
  actualOpen?: number | null;
  actualHigh?: number | null;
  actualLow?: number | null;
  actualClose?: number | null;
  actualVolume?: number | null;
  actualProvider?: string | null;
  sourceTsUtc?: string | null;
  bodyRange?: [number, number] | null;
  wickRange?: [number, number] | null;
  liveForecastPrice?: number | null;
  liveForecastLower?: number | null;
  liveForecastUpper?: number | null;
  liveForecastDate?: string | null;
  liveForecastModel?: string | null;
  liveForecastConfidence?: number | null;
  historicalForecastPrice?: number | null;
  historicalForecastLower?: number | null;
  historicalForecastUpper?: number | null;
  historicalForecastDate?: string | null;
  historicalForecastModel?: string | null;
  historicalForecastConfidence?: number | null;
  historicalForecastActual?: number | null;
  historicalForecastError?: number | null;
  historicalForecastErrorPct?: number | null;
};

export const FORECAST_SCALE_TOLERANCE = 0.15;

export function toDateKey(value: string): string {
  return value.slice(0, 10);
}

export function formatMoney(value: number | null | undefined): string {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return value.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

export function formatDate(value?: string | null): string {
  if (!value) return "-";
  const ts = new Date(value).getTime();
  if (Number.isNaN(ts)) return "-";
  return new Date(value).toLocaleString();
}

export function formatAge(value?: string | null): string {
  if (!value) return "-";
  const ts = new Date(value).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

export function formatPercent(value?: number | null): string {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return `${value >= 0 ? "+" : ""}${value.toFixed(2)}%`;
}

export function isValidPrice(value: unknown): value is number {
  return typeof value === "number" && Number.isFinite(value) && value > 0;
}

function collectCandlePrices(point: ChartPoint): number[] {
  if (!point.bodyRange) return [];
  return [point.actualOpen, point.actualLow, point.actualHigh, point.actualClose].filter(
    isValidPrice,
  );
}

function collectForecastLinePrices(point: ChartPoint): number[] {
  return [
    point.liveForecastPrice,
    point.historicalForecastPrice,
    point.liveForecastLower,
    point.liveForecastUpper,
    point.historicalForecastLower,
    point.historicalForecastUpper,
  ].filter(isValidPrice);
}

export function computePriceExtents(points: ChartPoint[]): { minLow: number; maxHigh: number } {
  const values = points.flatMap((point) => [
    ...collectCandlePrices(point),
    ...collectForecastLinePrices(point),
  ]);
  if (values.length === 0) return { minLow: 0, maxHigh: 0 };
  return {
    minLow: Math.min(...values),
    maxHigh: Math.max(...values),
  };
}

export function isForecastCompatible(
  lastActualClose: number | null | undefined,
  forecastCurrentPrice: number | null | undefined,
  tolerance = FORECAST_SCALE_TOLERANCE,
): boolean {
  if (!isValidPrice(lastActualClose) || !isValidPrice(forecastCurrentPrice)) {
    return false;
  }
  const ratio = forecastCurrentPrice / lastActualClose;
  return Math.abs(ratio - 1) <= tolerance;
}

export function computeForecastScaleFactor(
  lastActualClose: number | null | undefined,
  forecastCurrentPrice: number | null | undefined,
): number {
  if (!isValidPrice(lastActualClose) || !isValidPrice(forecastCurrentPrice)) {
    return 1;
  }
  return lastActualClose / forecastCurrentPrice;
}

export function formatChartDateLabel(dateLabel: string, includeYear: boolean): string {
  const parts = String(dateLabel).split("-");
  if (parts.length < 3) return dateLabel;
  if (includeYear) return `${parts[1]}/${parts[2]}/${parts[0].slice(2)}`;
  return `${parts[1]}/${parts[2]}`;
}

export function mapHistoryToPoints(
  rows: ForecastHistoryRecord[] | undefined,
  actualByDate: Map<string, number>,
): ChartPoint[] {
  return (rows ?? []).map((row) => {
    const dateKey = toDateKey(row.forecast_date);
    const actual = actualByDate.get(dateKey) ?? null;
    const previousDate = new Date(row.forecast_date);
    previousDate.setDate(previousDate.getDate() - 1);
    const previousActual = actualByDate.get(toDateKey(previousDate.toISOString())) ?? null;
    const error = actual != null ? actual - row.predicted_price : null;
    const errorPct =
      actual != null && actual !== 0 ? ((error ?? 0) / actual) * 100 : null;

    return {
      dateLabel: dateKey,
      historicalForecastPrice: row.predicted_price,
      historicalForecastLower: row.confidence_lower ?? null,
      historicalForecastUpper: row.confidence_upper ?? null,
      historicalForecastDate: row.forecast_date,
      historicalForecastModel: row.model_version,
      historicalForecastConfidence: row.confidence_score,
      historicalForecastActual: actual,
      historicalForecastError: error,
      historicalForecastErrorPct: errorPct,
      actualClose: actual ?? undefined,
    };
  });
}

export function mergePoints(points: ChartPoint[]): ChartPoint[] {
  const map = new Map<string, ChartPoint>();
  for (const point of points) {
    const existing = map.get(point.dateLabel) ?? { dateLabel: point.dateLabel };
    map.set(point.dateLabel, {
      ...existing,
      ...point,
      bodyRange: point.bodyRange ?? existing.bodyRange ?? null,
      wickRange: point.wickRange ?? existing.wickRange ?? null,
    });
  }
  return [...map.values()].sort((a, b) => a.dateLabel.localeCompare(b.dateLabel));
}

export function scaleForecastPointPrices<T extends {
  liveForecastPrice?: number | null;
  liveForecastLower?: number | null;
  liveForecastUpper?: number | null;
}>(point: T, scaleFactor: number): T {
  if (scaleFactor === 1) return point;
  const scale = (value: number | null | undefined) =>
    value != null && Number.isFinite(value) ? value * scaleFactor : value;
  return {
    ...point,
    liveForecastPrice: scale(point.liveForecastPrice),
    liveForecastLower: scale(point.liveForecastLower),
    liveForecastUpper: scale(point.liveForecastUpper),
  };
}

export function buildLiveForecastPoints(
  forecast: PriceForecastResponse | undefined,
  scaleFactor = 1,
): ChartPoint[] {
  if (!forecast?.predictions?.length) return [];

  return forecast.predictions
    .filter((p) => p.date.length >= 10)
    .map((p) =>
      scaleForecastPointPrices(
        {
          dateLabel: p.date.slice(0, 10),
          liveForecastPrice: p.predictedPrice,
          liveForecastLower: p.confidenceLower ?? null,
          liveForecastUpper: p.confidenceUpper ?? null,
          liveForecastDate: p.date,
          liveForecastModel: forecast.modelVersion,
          liveForecastConfidence: forecast.confidenceScore,
        },
        scaleFactor,
      ),
    );
}

export function buildForecastTrailPoints(
  forecast: PriceForecastResponse | undefined,
  liveForecastPoints: ChartPoint[],
  actualPoints: ChartPoint[],
  isIntraday: boolean,
  scaleFactor = 1,
): ChartPoint[] {
  if (isIntraday || !forecast?.predictions?.length || actualPoints.length === 0) {
    return liveForecastPoints;
  }

  const lastActual = actualPoints[actualPoints.length - 1];
  const lastActualDate = lastActual.dateLabel;
  const anchorPrice =
    lastActual?.actualClose ?? (forecast.currentPrice != null ? forecast.currentPrice * scaleFactor : null);

  if (anchorPrice == null) {
    return liveForecastPoints;
  }

  const futurePoints = liveForecastPoints.filter((point) => point.dateLabel > lastActualDate);

  return [
    {
      dateLabel: lastActualDate,
      liveForecastPrice: anchorPrice,
      liveForecastLower: anchorPrice,
      liveForecastUpper: anchorPrice,
      liveForecastDate: lastActual.sourceTsUtc ?? forecast.generatedAt,
      liveForecastModel: forecast.modelVersion,
      liveForecastConfidence: forecast.confidenceScore,
    },
    ...futurePoints,
  ];
}

export function computeYDomain(
  candles: ChartPoint[],
  forecastPoints: ChartPoint[],
  includeForecastInDomain: boolean,
): { minLow: number; maxHigh: number } {
  const candleExtents = computePriceExtents(candles);
  if (!includeForecastInDomain || forecastPoints.length === 0) {
    return candleExtents;
  }
  return computePriceExtents([...candles, ...forecastPoints]);
}

export function applyForecastOverlayToChartData(
  chartData: ChartPoint[],
  forecastTrailPoints: ChartPoint[],
): ChartPoint[] {
  if (forecastTrailPoints.length === 0) return chartData;

  const forecastByDate = new Map(
    forecastTrailPoints.map((point) => [point.dateLabel, point]),
  );

  return chartData.map((point) => {
    const overlay = forecastByDate.get(point.dateLabel);
    if (!overlay) return point;
    return {
      ...point,
      liveForecastPrice: overlay.liveForecastPrice ?? point.liveForecastPrice,
      liveForecastLower: overlay.liveForecastLower ?? point.liveForecastLower,
      liveForecastUpper: overlay.liveForecastUpper ?? point.liveForecastUpper,
      liveForecastDate: overlay.liveForecastDate ?? point.liveForecastDate,
      liveForecastModel: overlay.liveForecastModel ?? point.liveForecastModel,
      liveForecastConfidence: overlay.liveForecastConfidence ?? point.liveForecastConfidence,
    };
  });
}
