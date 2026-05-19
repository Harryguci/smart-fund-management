"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Switch, Tooltip as AntTooltip } from "antd";
import { RobotOutlined } from "@ant-design/icons";
import {
  Area,
  AreaChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  Cell,
  Brush,
  Line,
  ComposedChart,
} from "recharts";
import {
  useStockHistory,
  useStockIntraday,
  type EodBar,
  type IntradayPoint,
} from "../../queries/use-stock-history";
import {
  useForecastHistory,
  useRealTimeForecast,
} from "@/features/ai-intelligence/queries/use-price-forecast";
import { PriceForecastChart } from "@/features/ai-intelligence/components/price-forecast-chart";
import type {
  ForecastHistoryRecord,
  PriceForecastResponse,
} from "@/lib/api/price-forecasting";

interface PriceHistoryChartProps {
  symbol: string;
}

const RANGES = [
  { label: "1D", limit: 500, type: "intraday" },
  { label: "1W", limit: 5, type: "eod" },
  { label: "1M", limit: 22, type: "eod" },
  { label: "6M", limit: 130, type: "eod" },
  { label: "1Y", limit: 252, type: "eod" },
  { label: "5Y", limit: 1260, type: "eod" },
  { label: "ALL", limit: 5000, type: "eod" },
];

type ChartPoint = {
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

function toDateKey(value: string): string {
  return value.slice(0, 10);
}

function formatMoney(value: number | null | undefined): string {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return value.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

function formatDate(value?: string | null): string {
  if (!value) return "-";
  const ts = new Date(value).getTime();
  if (Number.isNaN(ts)) return "-";
  return new Date(value).toLocaleString();
}

function formatAge(value?: string | null): string {
  if (!value) return "-";
  const ts = new Date(value).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

function formatPercent(value?: number | null): string {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return `${value >= 0 ? "+" : ""}${value.toFixed(2)}%`;
}

function isValidPrice(value: unknown): value is number {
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

function computePriceExtents(points: ChartPoint[]): { minLow: number; maxHigh: number } {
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

function formatChartDateLabel(dateLabel: string, includeYear: boolean): string {
  const parts = String(dateLabel).split("-");
  if (parts.length < 3) return dateLabel;
  if (includeYear) return `${parts[1]}/${parts[2]}/${parts[0].slice(2)}`;
  return `${parts[1]}/${parts[2]}`;
}

function mapHistoryToPoints(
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
      // Keep the actual close available for merged rendering if an actual bar exists.
      actualClose: actual ?? undefined,
    };
  });
}

function mergePoints(points: ChartPoint[]): ChartPoint[] {
  const map = new Map<string, ChartPoint>();
  for (const point of points) {
    const existing = map.get(point.dateLabel) ?? { dateLabel: point.dateLabel };
    map.set(point.dateLabel, {
      ...existing,
      ...point,
      bodyRange:
        point.bodyRange ?? existing.bodyRange ?? null,
      wickRange:
        point.wickRange ?? existing.wickRange ?? null,
    });
  }
  return [...map.values()].sort((a, b) => a.dateLabel.localeCompare(b.dateLabel));
}

function ForecastTooltip({
  active,
  payload,
  label,
  isIntraday,
}: {
  active?: boolean;
  payload?: Array<{ payload: ChartPoint }>;
  label?: string;
  isIntraday: boolean;
}) {
  if (!active || !payload?.length) return null;

  const point = payload[0]!.payload;

  return (
    <div className="bg-[#0A0E14] border border-[var(--mg-border)] p-3 rounded-lg shadow-xl min-w-[240px]">
      <p className="text-[10px] text-[var(--mg-text-muted)] mb-2">{label}</p>

      {isIntraday ? (
        <div className="space-y-1 text-xs">
          <div className="flex justify-between gap-4">
            <span className="text-[var(--mg-text-muted)]">Close</span>
            <span className="font-semibold text-[var(--mg-text-primary)]">
              {formatMoney(point.actualClose)}
            </span>
          </div>
          <div className="flex justify-between gap-4">
            <span className="text-[var(--mg-text-muted)]">Volume</span>
            <span className="text-[var(--mg-text-primary)]">
              {point.actualVolume?.toLocaleString() ?? "-"}
            </span>
          </div>
          <div className="flex justify-between gap-4">
            <span className="text-[var(--mg-text-muted)]">Provider</span>
            <span className="text-[var(--mg-text-primary)]">{point.actualProvider ?? "-"}</span>
          </div>
          <div className="flex justify-between gap-4">
            <span className="text-[var(--mg-text-muted)]">Source TS</span>
            <span className="text-[var(--mg-text-primary)]">{formatDate(point.sourceTsUtc)}</span>
          </div>
        </div>
      ) : (
        <div className="space-y-1 text-xs">
          <div className="flex justify-between gap-4">
            <span className="text-[var(--mg-text-muted)]">Actual</span>
            <span className="font-semibold text-[var(--mg-text-primary)]">
              {formatMoney(point.actualClose)}
            </span>
          </div>
          {point.historicalForecastPrice != null && (
            <>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Forecast</span>
                <span className="font-semibold text-[var(--mg-accent-start)]">
                  {formatMoney(point.historicalForecastPrice)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Error</span>
                <span
                  className={
                    (point.historicalForecastError ?? 0) >= 0
                      ? "text-emerald-400"
                      : "text-rose-400"
                  }
                >
                  {formatMoney(point.historicalForecastError)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Error %</span>
                <span className="text-[var(--mg-text-primary)]">
                  {formatPercent(point.historicalForecastErrorPct)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Model</span>
                <span className="text-[var(--mg-text-primary)]">
                  {point.historicalForecastModel ?? "-"}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Confidence</span>
                <span className="text-[var(--mg-text-primary)]">
                  {point.historicalForecastConfidence != null
                    ? `${Math.round(point.historicalForecastConfidence * 100)}%`
                    : "-"}
                </span>
              </div>
            </>
          )}
          {point.liveForecastPrice != null && (
            <>
              <div className="flex justify-between gap-4 border-t border-[var(--mg-border)] pt-1 mt-1">
                <span className="text-[var(--mg-text-muted)]">Live forecast</span>
                <span className="font-semibold text-[var(--mg-info)]">
                  {formatMoney(point.liveForecastPrice)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Band</span>
                <span className="text-[var(--mg-text-primary)]">
                  {formatMoney(point.liveForecastLower)} / {formatMoney(point.liveForecastUpper)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Forecast model</span>
                <span className="text-[var(--mg-text-primary)]">{point.liveForecastModel ?? "-"}</span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-[var(--mg-text-muted)]">Forecast confidence</span>
                <span className="text-[var(--mg-text-primary)]">
                  {point.liveForecastConfidence != null
                    ? `${Math.round(point.liveForecastConfidence * 100)}%`
                    : "-"}
                </span>
              </div>
            </>
          )}
        </div>
      )}
    </div>
  );
}

export function PriceHistoryChart({ symbol }: PriceHistoryChartProps) {
  const t = useTranslations("AdminMarket");
  const [selectedRange, setSelectedRange] = React.useState(RANGES[4]);
  const [zoomRange, setZoomRange] = React.useState<{
    start?: number;
    end?: number;
  }>({});
  const [showForecast, setShowForecast] = React.useState(true);

  const isIntraday = selectedRange.type === "intraday";

  const {
    data: eodData,
    isLoading: eodLoading,
    isError: eodError,
  } = useStockHistory(symbol, selectedRange.limit);

  const {
    data: intraData,
    isLoading: intraLoading,
    isError: intraError,
  } = useStockIntraday(symbol, selectedRange.limit);

  const liveForecastQuery = useRealTimeForecast(symbol, 30);
  const forecastHistoryQuery = useForecastHistory(symbol, 24);

  const isLoading = isIntraday ? intraLoading : eodLoading;
  const isError = isIntraday ? intraError : eodError;
  const rawData = isIntraday ? intraData?.points : eodData?.bars;

  React.useEffect(() => {
    setZoomRange({});
  }, [selectedRange, showForecast]);

  const actualPoints = React.useMemo(() => {
    if (!rawData) return [];

    if (isIntraday) {
      const points = rawData as IntradayPoint[];
      if (points.length === 0) return [];

      const sorted = [...points].sort(
        (a, b) => new Date(a.tsUtc).getTime() - new Date(b.tsUtc).getTime(),
      );
      const lastPointDate = new Date(sorted[sorted.length - 1].tsUtc).toLocaleDateString();
      const lastSessionPoints = sorted.filter(
        (p) => new Date(p.tsUtc).toLocaleDateString() === lastPointDate,
      );

      return lastSessionPoints.map((p, idx) => ({
        dateLabel: new Date(p.tsUtc).toISOString().slice(0, 10),
        actualClose: p.lastPrice,
        actualOpen: p.lastPrice,
        actualHigh: p.lastPrice,
        actualLow: p.lastPrice,
        actualVolume: p.volume ?? null,
        actualProvider: p.provider ?? null,
        sourceTsUtc: p.providerTsUtc ?? p.tsUtc,
        bodyRange: [p.lastPrice, p.lastPrice] as [number, number],
        wickRange: [p.lastPrice, p.lastPrice] as [number, number],
        time: new Date(p.tsUtc).getTime() + idx,
      }));
    }

    const bars = [...(rawData as EodBar[])].sort((a, b) =>
      a.barDate.localeCompare(b.barDate),
    );

    return bars.map((b) => ({
      dateLabel: b.barDate,
      actualOpen: b.open,
      actualHigh: b.high,
      actualLow: b.low,
      actualClose: b.close,
      actualVolume: b.volume,
      actualProvider: b.provider ?? null,
      sourceTsUtc: b.sourceTsUtc ?? null,
      bodyRange: [Math.min(b.open, b.close), Math.max(b.open, b.close)] as [number, number],
      wickRange: [b.low, b.high] as [number, number],
    }));
  }, [rawData, isIntraday]);

  const actualByDate = React.useMemo(() => {
    const map = new Map<string, number>();
    for (const point of actualPoints) {
      if (point.actualClose != null) {
        map.set(point.dateLabel, point.actualClose);
      }
    }
    return map;
  }, [actualPoints]);

  const liveForecastPoints = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    if (!forecast?.predictions?.length) return [];

    return forecast.predictions
      .filter((p) => p.date.length >= 10)
      .map((p) => ({
      dateLabel: p.date.slice(0, 10),
      liveForecastPrice: p.predictedPrice,
      liveForecastLower: p.confidenceLower ?? null,
      liveForecastUpper: p.confidenceUpper ?? null,
      liveForecastDate: p.date,
      liveForecastModel: forecast.modelVersion,
      liveForecastConfidence: forecast.confidenceScore,
      liveForecastCurrentPrice: forecast.currentPrice,
    }));
  }, [liveForecastQuery.data]);

  const forecastTrailPoints = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    if (isIntraday || !forecast?.predictions?.length || actualPoints.length === 0) {
      return liveForecastPoints;
    }

    const lastActual = actualPoints[actualPoints.length - 1];
    const lastActualDate = lastActual.dateLabel;
    const anchorPrice =
      lastActual?.actualClose ?? forecast.currentPrice ?? null;

    if (anchorPrice == null) {
      return liveForecastPoints;
    }

    const futurePoints = liveForecastPoints.filter(
      (point) => point.dateLabel > lastActualDate,
    );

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
  }, [actualPoints, isIntraday, liveForecastPoints, liveForecastQuery.data]);

  const forecastHistoryPoints = React.useMemo(() => {
    const history = forecastHistoryQuery.data?.history ?? [];
    return mapHistoryToPoints(history, actualByDate).filter((point) =>
      actualByDate.has(point.dateLabel),
    );
  }, [actualByDate, forecastHistoryQuery.data]);

  const historicalChartData = React.useMemo(() => {
    return mergePoints([
      ...actualPoints,
      ...(showForecast && !isIntraday ? forecastHistoryPoints : []),
    ]);
  }, [actualPoints, forecastHistoryPoints, showForecast, isIntraday]);

  const chartData = React.useMemo(() => {
    if (isIntraday) {
      return historicalChartData.length > 0 ? historicalChartData : actualPoints;
    }

    if (!showForecast || forecastTrailPoints.length === 0) {
      return historicalChartData;
    }

    return mergePoints([...historicalChartData, ...forecastTrailPoints]);
  }, [actualPoints, forecastTrailPoints, historicalChartData, isIntraday, showForecast]);

  const displayData = React.useMemo(() => {
    if (!isIntraday && zoomRange.start !== undefined && zoomRange.end !== undefined) {
      return chartData.slice(zoomRange.start, zoomRange.end + 1);
    }
    return chartData;
  }, [chartData, isIntraday, zoomRange.end, zoomRange.start]);

  const xAxisIncludesYear = React.useMemo(() => {
    if (displayData.length === 0) return false;

    const years = new Set(
      displayData
        .map((point) => point.dateLabel.slice(0, 4))
        .filter((year) => /^\d{4}$/.test(year)),
    );

    return years.size > 1 || (showForecast && forecastTrailPoints.length > 0);
  }, [displayData, forecastTrailPoints.length, showForecast]);

  const visibleLowHigh = React.useMemo(() => {
    const visibleDates = new Set(displayData.map((point) => point.dateLabel));
    const candles = displayData.filter((point) => point.bodyRange);
    const visibleLiveForecast = showForecast
      ? forecastTrailPoints.filter((point) => visibleDates.has(point.dateLabel))
      : [];
    const visibleHistoricalForecast = showForecast
      ? forecastHistoryPoints.filter((point) => visibleDates.has(point.dateLabel))
      : [];

    return computePriceExtents([
      ...candles,
      ...visibleLiveForecast,
      ...visibleHistoricalForecast,
    ]);
  }, [displayData, forecastHistoryPoints, forecastTrailPoints, showForecast]);

  const forecastMetrics = React.useMemo(() => {
    const compared = forecastHistoryPoints.filter(
      (p) => p.historicalForecastError != null && p.historicalForecastActual != null,
    );

    if (compared.length === 0) {
      return {
        count: 0,
        mae: null as number | null,
        mape: null as number | null,
        directionalAccuracy: null as number | null,
      };
    }

    let absErrorSum = 0;
    let absPctSum = 0;
    let directionHits = 0;
    let directionCount = 0;

    for (const item of compared) {
      const error = Math.abs(item.historicalForecastError ?? 0);
      absErrorSum += error;
      if (item.historicalForecastActual && item.historicalForecastActual !== 0) {
        absPctSum += error / Math.abs(item.historicalForecastActual);
      }

      const currentDate = item.historicalForecastDate ?? "";
      const previousDate = new Date(currentDate);
      previousDate.setDate(previousDate.getDate() - 1);
      const previousActual =
        actualByDate.get(previousDate.toISOString().slice(0, 10)) ?? null;
      const actual = item.historicalForecastActual ?? null;
      const forecast = item.historicalForecastPrice ?? null;

      if (previousActual != null && actual != null && forecast != null) {
        const actualDirection = actual - previousActual;
        const forecastDirection = forecast - previousActual;
        if ((actualDirection >= 0 && forecastDirection >= 0) || (actualDirection < 0 && forecastDirection < 0)) {
          directionHits += 1;
        }
        directionCount += 1;
      }
    }

    return {
      count: compared.length,
      mae: absErrorSum / compared.length,
      mape: absPctSum / compared.length,
      directionalAccuracy: directionCount > 0 ? directionHits / directionCount : null,
    };
  }, [actualByDate, forecastHistoryPoints]);

  const liveForecastSummary = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    if (!forecast?.predictions?.length) return null;
    const last = forecast.predictions[forecast.predictions.length - 1];
    return {
      modelVersion: forecast.modelVersion,
      confidenceScore: forecast.confidenceScore,
      currentPrice: forecast.currentPrice,
      lastPredictedPrice: last.predictedPrice,
      lastLower: last.confidenceLower,
      lastUpper: last.confidenceUpper,
      generatedAt: forecast.generatedAt,
      modelsUsed: forecast.modelsUsed ?? [],
    };
  }, [liveForecastQuery.data]);

  const forecastAuditRows = React.useMemo(() => {
    return [...forecastHistoryPoints]
      .sort((a, b) => (b.historicalForecastDate ?? "").localeCompare(a.historicalForecastDate ?? ""))
      .slice(0, 12);
  }, [forecastHistoryPoints]);

  const forecastPointCount = React.useMemo(() => {
    const historyCount = forecastHistoryQuery.data?.history?.length ?? 0;
    const liveCount = liveForecastQuery.data?.predictions?.length ?? 0;
    return Math.max(historyCount, liveCount);
  }, [forecastHistoryQuery.data, liveForecastQuery.data]);

  const forecastRegion = React.useMemo(() => {
    if (!showForecast || isIntraday || forecastTrailPoints.length === 0) return null;
    const firstForecast = forecastTrailPoints.find((p) => p.liveForecastPrice != null);
    const lastForecast = [...forecastTrailPoints].reverse().find((p) => p.liveForecastPrice != null);
    if (!firstForecast || !lastForecast) return null;

    return {
      start: firstForecast.dateLabel,
      end: lastForecast.dateLabel,
      firstPrice: firstForecast.liveForecastPrice ?? null,
    };
  }, [forecastTrailPoints, isIntraday, showForecast]);

  if (isLoading) {
    return (
      <div className="w-full h-[450px] flex items-center justify-center mg-card">
        <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
      </div>
    );
  }

  if (isError || !rawData || rawData.length === 0) {
    return (
      <div className="w-full h-[450px] flex items-center justify-center mg-card">
        <div className="text-center space-y-2">
          <p className="text-sm text-[var(--mg-text-muted)]">
            {t("noData", { defaultValue: "No history data available" })}
          </p>
          <button
            onClick={() => setSelectedRange({ ...selectedRange })}
            className="text-xs text-[var(--mg-accent-start)] hover:underline"
          >
            Retry
          </button>
        </div>
      </div>
    );
  }

  const priceSpan = visibleLowHigh.maxHigh - visibleLowHigh.minLow;
  const padding = Math.max(priceSpan * 0.08, visibleLowHigh.maxHigh * 0.01, 1);
  const yDomainMin = Math.max(0, visibleLowHigh.minLow - padding);
  const yDomainMax = visibleLowHigh.maxHigh + padding;

  return (
    <div className="w-full mg-card p-4 flex flex-col gap-4">
      <div className="flex items-start justify-between gap-4">
        <div className="space-y-1">
          <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
            {isIntraday
              ? t("intradayTitle", { defaultValue: "Intraday Performance" })
              : t("priceHistoryTitle", { defaultValue: "Price History" })}
          </h3>
          {!isIntraday && liveForecastSummary && (
            <p className="text-[11px] text-[var(--mg-text-secondary)] max-w-2xl">
              Forecast model {liveForecastSummary.modelVersion} expects {formatMoney(liveForecastSummary.lastPredictedPrice)} next, from current {formatMoney(liveForecastSummary.currentPrice)}.
              {forecastMetrics.count > 0
                ? ` Historical forecast MAE ${formatMoney(forecastMetrics.mae)}, directional accuracy ${forecastMetrics.directionalAccuracy != null ? `${Math.round(forecastMetrics.directionalAccuracy * 100)}%` : "-"}`
                : " No forecast history available yet."}
            </p>
          )}
        </div>

        <div className="flex flex-wrap items-center gap-4">
          {!isIntraday && liveForecastSummary && (
            <div className="hidden md:flex flex-wrap items-center gap-2">
              <span className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider">Model</span>
              <span className="text-[10px] font-bold text-[var(--mg-text-primary)]">{liveForecastSummary.modelVersion}</span>
              <span className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider">Confidence</span>
              <span className="text-[10px] font-bold text-[var(--mg-text-primary)]">{Math.round(liveForecastSummary.confidenceScore * 100)}%</span>
            </div>
          )}

          <div className="flex items-center gap-2 px-3 py-1 bg-[var(--mg-bg-elevated)] rounded-lg border border-[var(--mg-border)]">
            <RobotOutlined
              className={showForecast ? "text-[var(--mg-accent-start)]" : "text-[var(--mg-text-muted)]"}
            />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              Forecast overlay
            </span>
            <Switch
              size="small"
              checked={showForecast}
              onChange={setShowForecast}
              disabled={isIntraday || !liveForecastQuery.data}
            />
          </div>

          <div className="flex gap-1 p-1 bg-[var(--mg-bg-elevated)] rounded-lg border border-[var(--mg-border)]">
            {RANGES.map((r) => (
              <button
                key={r.label}
                onClick={() => setSelectedRange(r)}
                className={`px-3 py-1 text-[10px] font-bold rounded-md transition-all ${
                  selectedRange.label === r.label
                    ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)] shadow-lg"
                    : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:bg-[var(--mg-bg-primary)]"
                }`}
              >
                {r.label}
              </button>
            ))}
          </div>
        </div>
      </div>

      {!isIntraday && (
        <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
          <div className="mg-card p-3">
            <p className="text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">Forecast points</p>
            <p className="mt-1 text-lg font-black text-[var(--mg-text-primary)]">{forecastPointCount}</p>
          </div>
          <div className="mg-card p-3">
            <p className="text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">MAE</p>
            <p className="mt-1 text-lg font-black text-[var(--mg-text-primary)]">
              {forecastMetrics.mae != null ? formatMoney(forecastMetrics.mae) : "-"}
            </p>
          </div>
          <div className="mg-card p-3">
            <p className="text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">MAPE</p>
            <p className="mt-1 text-lg font-black text-[var(--mg-text-primary)]">
              {forecastMetrics.mape != null ? formatPercent(forecastMetrics.mape * 100) : "-"}
            </p>
          </div>
          <div className="mg-card p-3">
            <p className="text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">Directional hit</p>
            <p className="mt-1 text-lg font-black text-[var(--mg-text-primary)]">
              {forecastMetrics.directionalAccuracy != null
                ? `${Math.round(forecastMetrics.directionalAccuracy * 100)}%`
                : "-"}
            </p>
          </div>
        </div>
      )}

      <div
        className={`w-full ${
          isIntraday
            ? "h-[280px] md:h-[320px]"
            : "h-[320px] md:h-[380px] lg:h-[420px]"
        }`}
      >
        <ResponsiveContainer width="100%" height="100%">
          {isIntraday ? (
            <AreaChart data={chartData} margin={{ top: 10, right: 10, left: 0, bottom: 0 }}>
              <defs>
                <linearGradient id="colorPrice" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor="var(--mg-accent-start)" stopOpacity={0.3} />
                  <stop offset="95%" stopColor="var(--mg-accent-start)" stopOpacity={0} />
                </linearGradient>
              </defs>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--mg-border)" vertical={false} />
              <XAxis
                type="number"
                dataKey="time"
                domain={["dataMin", "dataMax"]}
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickMargin={8}
                minTickGap={50}
                tickFormatter={(v) => {
                  try {
                    return new Date(v).toLocaleTimeString([], {
                      hour: "2-digit",
                      minute: "2-digit",
                      second: "2-digit",
                    });
                  } catch {
                    return v;
                  }
                }}
              />
              <YAxis
                domain={[yDomainMin, yDomainMax]}
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickFormatter={(v) => v.toLocaleString()}
                orientation="right"
                tickMargin={8}
              />
              <Tooltip
                content={<ForecastTooltip isIntraday />}
                labelFormatter={(v) => {
                  try {
                    return new Date(v).toLocaleString();
                  } catch {
                    return String(v);
                  }
                }}
              />
              <Area
                type="linear"
                dataKey="actualClose"
                stroke="var(--mg-accent-start)"
                fillOpacity={1}
                fill="url(#colorPrice)"
                strokeWidth={2}
                isAnimationActive={false}
                connectNulls
              />
            </AreaChart>
          ) : (
            <ComposedChart data={displayData} margin={{ top: 10, right: 10, left: 0, bottom: 0 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--mg-border)" vertical={false} />
              <XAxis xAxisId="wick" dataKey="dateLabel" hide />
              <XAxis
                xAxisId="body"
                dataKey="dateLabel"
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickMargin={8}
                tickFormatter={(v) =>
                  formatChartDateLabel(String(v), xAxisIncludesYear)
                }
              />
              <YAxis
                domain={[yDomainMin, yDomainMax]}
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickFormatter={(v) => v.toLocaleString()}
                orientation="right"
                tickMargin={8}
              />
              <Tooltip content={<ForecastTooltip isIntraday={false} />} />

              <Bar
                xAxisId="wick"
                dataKey="wickRange"
                barSize={1}
                isAnimationActive={false}
              >
                {displayData.map((entry, index) => {
                  if (!entry.wickRange) {
                    return <Cell key={`wick-${index}`} fill="transparent" />;
                  }
                  const bullish = (entry.actualClose ?? 0) >= (entry.actualOpen ?? 0);
                  return (
                    <Cell
                      key={`wick-${index}`}
                      fill={bullish ? "#10b981" : "#ef4444"}
                    />
                  );
                })}
              </Bar>

              <Bar
                xAxisId="body"
                dataKey="bodyRange"
                barSize={selectedRange.limit > 500 ? 2 : 8}
                isAnimationActive={false}
              >
                {displayData.map((entry, index) => {
                  if (!entry.bodyRange) {
                    return <Cell key={`body-${index}`} fill="transparent" />;
                  }
                  const bullish = (entry.actualClose ?? 0) >= (entry.actualOpen ?? 0);
                  return (
                    <Cell
                      key={`body-${index}`}
                      fill={bullish ? "#10b981" : "#ef4444"}
                    />
                  );
                })}
              </Bar>

              {showForecast && forecastTrailPoints.length > 0 && (
                <Line
                  xAxisId="body"
                  data={forecastTrailPoints}
                  type="monotone"
                  dataKey="liveForecastPrice"
                  stroke="var(--mg-info)"
                  strokeWidth={2}
                  dot={false}
                  connectNulls
                  isAnimationActive={false}
                />
              )}

              {showForecast && forecastHistoryPoints.length > 0 && (
                <Line
                  xAxisId="body"
                  data={forecastHistoryPoints}
                  type="monotone"
                  dataKey="historicalForecastPrice"
                  stroke="var(--mg-text-muted)"
                  strokeWidth={2}
                  dot={false}
                  strokeDasharray="3 4"
                  connectNulls
                  isAnimationActive={false}
                />
              )}

              <Brush
                dataKey="dateLabel"
                height={30}
                stroke="var(--mg-accent-start)"
                fill="var(--mg-bg-elevated)"
                tickFormatter={() => ""}
                startIndex={zoomRange.start}
                endIndex={zoomRange.end}
                onChange={(obj: any) =>
                  setZoomRange({ start: obj.startIndex, end: obj.endIndex })
                }
              />
            </ComposedChart>
          )}
        </ResponsiveContainer>
      </div>

      {!isIntraday && showForecast && liveForecastQuery.data && (
        <div className="space-y-2">
          <div className="flex items-center justify-between gap-3">
            <div>
              <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                Forecast outlook
              </p>
              <p className="text-[11px] text-[var(--mg-text-secondary)]">
                Detailed trajectory and confidence bands below.
              </p>
            </div>
            {forecastRegion && (
              <div className="text-[10px] text-[var(--mg-text-muted)]">
                Forecast window: {forecastRegion.start} to {forecastRegion.end}
              </div>
            )}
          </div>

          <div className="rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/20 p-3">
            <PriceForecastChart
              data={liveForecastQuery.data as PriceForecastResponse}
              height={280}
            />
          </div>
        </div>
      )}

      {!isIntraday && (
        <div className="space-y-2">
          <div className="flex items-center justify-between gap-3">
            <div>
              <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                Forecast audit
              </p>
              <p className="text-[11px] text-[var(--mg-text-secondary)]">
                Latest forecast runs compared against realized prices.
              </p>
            </div>
            <div className="text-[10px] text-[var(--mg-text-muted)]">
              Showing {forecastAuditRows.length} rows
            </div>
          </div>

          <div className="max-h-[280px] overflow-auto rounded-lg border border-[var(--mg-border)]">
            <table className="min-w-full text-xs">
              <thead className="bg-[var(--mg-border-ghost)]/25">
                <tr className="text-[10px] uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                  <th className="px-4 py-2 text-left font-bold">Forecast date</th>
                  <th className="px-3 py-2 text-left font-bold">Model</th>
                  <th className="px-3 py-2 text-right font-bold">Predicted</th>
                  <th className="px-3 py-2 text-right font-bold">Actual</th>
                  <th className="px-3 py-2 text-right font-bold">Error</th>
                  <th className="px-3 py-2 text-right font-bold">Error %</th>
                  <th className="px-3 py-2 text-right font-bold">Confidence</th>
                  <th className="px-4 py-2 text-right font-bold">Source age</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/20">
                {forecastAuditRows.length === 0 ? (
                  <tr>
                    <td className="px-4 py-4 text-sm text-[var(--mg-text-muted)]" colSpan={8}>
                      No forecast history yet.
                    </td>
                  </tr>
                ) : (
                  forecastAuditRows.map((row) => {
                    const up = (row.historicalForecastError ?? 0) >= 0;
                    return (
                      <tr key={`${row.historicalForecastDate}-${row.historicalForecastModel}-${row.historicalForecastPrice}`} className="text-[11px] text-[var(--mg-text-secondary)]">
                        <td className="px-4 py-2 text-[var(--mg-text-primary)] font-medium">
                          {formatDate(row.historicalForecastDate)}
                        </td>
                        <td className="px-3 py-2">
                          {row.historicalForecastModel ?? "-"}
                        </td>
                        <td className="px-3 py-2 text-right text-[var(--mg-text-primary)] font-semibold">
                          {formatMoney(row.historicalForecastPrice)}
                        </td>
                        <td className="px-3 py-2 text-right">
                          {formatMoney(row.historicalForecastActual)}
                        </td>
                        <td className="px-3 py-2 text-right">
                          <span className={up ? "text-emerald-400" : "text-rose-400"}>
                            {formatMoney(row.historicalForecastError)}
                          </span>
                        </td>
                        <td className="px-3 py-2 text-right">
                          {formatPercent(row.historicalForecastErrorPct)}
                        </td>
                        <td className="px-3 py-2 text-right">
                          {row.historicalForecastConfidence != null
                            ? `${Math.round(row.historicalForecastConfidence * 100)}%`
                            : "-"}
                        </td>
                        <td className="px-4 py-2 text-right text-[var(--mg-text-muted)]">
                          {formatAge(row.historicalForecastDate)}
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {!isIntraday && showForecast && forecastHistoryPoints.length > 0 && (
        <div className="text-[10px] text-[var(--mg-text-muted)] flex flex-wrap gap-x-4 gap-y-1">
          <span>Forecast history points: {forecastHistoryPoints.length}</span>
          <span>Compared points: {forecastMetrics.count}</span>
          <span>Last forecast update: {formatAge(liveForecastSummary?.generatedAt)}</span>
        </div>
      )}
    </div>
  );
}
