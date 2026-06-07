"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Switch, Collapse } from "antd";
import { RobotOutlined, WarningOutlined, LoadingOutlined } from "@ant-design/icons";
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
  LineChart,
  ComposedChart,
  ReferenceArea,
  Legend,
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
import { usePfsMultiHorizonForecast } from "@/features/ai-intelligence/queries/use-price-forecast";
import { ForecastHorizonSelector } from "./ForecastHorizonSelector";
import {
  type ForecastHorizonTier,
  HORIZON_DAYS_BY_TIER,
  FORECAST_HORIZON_TIERS,
} from "../../constants/forecast-horizons";
import { PriceForecastChart } from "@/features/ai-intelligence/components/price-forecast-chart";
import type { PriceForecastResponse } from "@/lib/api/price-forecasting";
import {
  type ChartPoint,
  applyForecastOverlayToChartData,
  buildForecastTrailPoints,
  buildLiveForecastPoints,
  computeForecastScaleFactor,
  computeYDomain,
  formatAge,
  formatChartDateLabel,
  formatDate,
  formatMoney,
  formatPercent,
  isForecastCompatible,
  mapHistoryToPoints,
  mergePoints,
} from "./price-history-chart-utils";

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
    <div className="bg-[#0A0E14]/90 border border-[var(--mg-border)] p-2 rounded-lg shadow-xl max-w-[200px]">
      <p className="text-[10px] text-[var(--mg-text-muted)] mb-1.5">{label}</p>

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
  const tHorizon = useTranslations("MarketData");
  const [selectedRange, setSelectedRange] = React.useState(RANGES[4]);
  const [selectedTier, setSelectedTier] = React.useState<ForecastHorizonTier>("medium");
  const [zoomRange, setZoomRange] = React.useState<{
    start?: number;
    end?: number;
  }>({});
  const [showForecast, setShowForecast] = React.useState(false);
  const [showForecastDetail, setShowForecastDetail] = React.useState(false);
  const [showForecastAudit, setShowForecastAudit] = React.useState(false);
  const [showMultiCompare, setShowMultiCompare] = React.useState(false);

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

  const liveForecastQuery = useRealTimeForecast(symbol, selectedTier);
  const multiHorizonQuery = usePfsMultiHorizonForecast(
    symbol,
    showForecast && !isIntraday && showMultiCompare,
  );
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

  const lastActualClose = actualPoints.at(-1)?.actualClose ?? null;

  const forecastCompatible = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    if (!forecast) return false;
    return isForecastCompatible(lastActualClose, forecast.currentPrice);
  }, [lastActualClose, liveForecastQuery.data]);

  const forecastScaleFactor = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    if (!forecast || !forecastCompatible) return 1;
    return computeForecastScaleFactor(lastActualClose, forecast.currentPrice);
  }, [forecastCompatible, lastActualClose, liveForecastQuery.data]);

  const liveForecastPoints = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    return buildLiveForecastPoints(forecast, forecastScaleFactor);
  }, [forecastScaleFactor, liveForecastQuery.data]);

  const forecastTrailPoints = React.useMemo(() => {
    const forecast = liveForecastQuery.data as PriceForecastResponse | undefined;
    return buildForecastTrailPoints(
      forecast,
      liveForecastPoints,
      actualPoints,
      isIntraday,
      forecastScaleFactor,
    );
  }, [actualPoints, forecastScaleFactor, isIntraday, liveForecastPoints, liveForecastQuery.data]);

  const forecastHistoryPoints = React.useMemo(() => {
    const history = forecastHistoryQuery.data?.history ?? [];
    return mapHistoryToPoints(history, actualByDate).filter((point) =>
      actualByDate.has(point.dateLabel),
    );
  }, [actualByDate, forecastHistoryQuery.data]);
  const forecastLoading =
    liveForecastQuery.isLoading ||
    liveForecastQuery.isFetching ||
    multiHorizonQuery.isLoading ||
    multiHorizonQuery.isFetching ||
    forecastHistoryQuery.isLoading ||
    forecastHistoryQuery.isFetching;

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

    if (!showForecast || !forecastCompatible || forecastTrailPoints.length === 0) {
      return historicalChartData;
    }

    return mergePoints([...historicalChartData, ...forecastTrailPoints]);
  }, [
    actualPoints,
    forecastCompatible,
    forecastTrailPoints,
    historicalChartData,
    isIntraday,
    showForecast,
  ]);

  const overlayChartData = React.useMemo(() => {
    if (!showForecast || !forecastCompatible || forecastTrailPoints.length === 0) {
      return chartData;
    }
    return applyForecastOverlayToChartData(chartData, forecastTrailPoints);
  }, [chartData, forecastCompatible, forecastTrailPoints, showForecast]);

  const displayData = React.useMemo(() => {
    const base = overlayChartData;
    if (!isIntraday && zoomRange.start !== undefined && zoomRange.end !== undefined) {
      return base.slice(zoomRange.start, zoomRange.end + 1);
    }
    return base;
  }, [isIntraday, overlayChartData, zoomRange.end, zoomRange.start]);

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
    const candles = displayData.filter((point) => point.bodyRange);
    const includeForecastInDomain =
      showForecast && forecastCompatible && forecastTrailPoints.length > 0;

    const visibleDates = new Set(displayData.map((point) => point.dateLabel));
    const visibleLiveForecast = includeForecastInDomain
      ? forecastTrailPoints.filter((point) => visibleDates.has(point.dateLabel))
      : [];
    const visibleHistoricalForecast =
      showForecast && forecastCompatible
        ? forecastHistoryPoints.filter((point) => visibleDates.has(point.dateLabel))
        : [];

    return computeYDomain(candles, [...visibleLiveForecast, ...visibleHistoricalForecast], includeForecastInDomain);
  }, [displayData, forecastCompatible, forecastHistoryPoints, forecastTrailPoints, showForecast]);

  const showForecastOverlayLine =
    showForecast && forecastCompatible && forecastTrailPoints.length > 0;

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

  const multiCompareSeries = React.useMemo(() => {
    const tiers = multiHorizonQuery.data?.tiers;
    if (!tiers) return [];

    const byDay: Record<number, Record<string, number | string>> = {};
    for (const tier of FORECAST_HORIZON_TIERS) {
      const fc = tiers[tier];
      if (!fc?.predictions?.length) continue;
      fc.predictions.forEach((point, index) => {
        const day = index + 1;
        if (!byDay[day]) byDay[day] = { day: `D+${day}` };
        byDay[day][tier] = point.predictedPrice;
      });
    }

    return Object.keys(byDay)
      .map(Number)
      .sort((a, b) => a - b)
      .map((day) => byDay[day]);
  }, [multiHorizonQuery.data]);

  const forecastRegion = React.useMemo(() => {
    if (!showForecastOverlayLine || isIntraday || forecastTrailPoints.length === 0) return null;
    const firstForecast = forecastTrailPoints.find((p) => p.liveForecastPrice != null);
    const lastForecast = [...forecastTrailPoints].reverse().find((p) => p.liveForecastPrice != null);
    if (!firstForecast || !lastForecast) return null;

    return {
      start: firstForecast.dateLabel,
      end: lastForecast.dateLabel,
      firstPrice: firstForecast.liveForecastPrice ?? null,
    };
  }, [forecastTrailPoints, isIntraday, showForecastOverlayLine]);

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
              {tHorizon("horizonOverlayLabel", {
                tier: tHorizon(`horizonTier.${selectedTier}`),
                days: HORIZON_DAYS_BY_TIER[selectedTier],
              })}{" "}
              {liveForecastSummary.modelVersion} expects {formatMoney(liveForecastSummary.lastPredictedPrice)} next, from current {formatMoney(liveForecastSummary.currentPrice)}.
              {forecastMetrics.count > 0
                ? ` Historical forecast MAE ${formatMoney(forecastMetrics.mae)}, directional accuracy ${forecastMetrics.directionalAccuracy != null ? `${Math.round(forecastMetrics.directionalAccuracy * 100)}%` : "-"}`
                : " No forecast history available yet."}
            </p>
          )}
        </div>

        <div className="flex flex-wrap items-center gap-4">
          {!isIntraday && (
            <ForecastHorizonSelector
              value={selectedTier}
              onChange={(tier) => {
                setSelectedTier(tier);
                setZoomRange({});
              }}
            />
          )}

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
              disabled={isIntraday || liveForecastQuery.isLoading || !liveForecastQuery.data}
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

      {forecastLoading && (
        <div className="flex items-center gap-2 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-[11px] text-[var(--mg-text-muted)]">
          <LoadingOutlined className="text-[var(--mg-accent-start)]" />
          <span>Loading forecast data...</span>
        </div>
      )}

      {!isIntraday && showForecast && liveForecastQuery.data && !forecastCompatible && (
        <div className="flex items-start gap-2 rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-[11px] text-amber-200">
          <WarningOutlined className="mt-0.5 shrink-0" />
          <span>
            Forecast price scale differs from chart EOD data — overlay line hidden. Check EOD sync or open forecast details below.
          </span>
        </div>
      )}

      {!isIntraday && showForecast && liveForecastSummary && (
        <div className="flex flex-wrap items-center gap-2">
          <span className="inline-flex items-center gap-1 rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-2 py-1 text-[10px] text-[var(--mg-text-secondary)]">
            <span className="uppercase tracking-wider text-[var(--mg-text-muted)]">Points</span>
            <span className="font-bold text-[var(--mg-text-primary)]">{forecastPointCount}</span>
          </span>
          {forecastMetrics.mae != null && (
            <span className="inline-flex items-center gap-1 rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-2 py-1 text-[10px] text-[var(--mg-text-secondary)]">
              <span className="uppercase tracking-wider text-[var(--mg-text-muted)]">MAE</span>
              <span className="font-bold text-[var(--mg-text-primary)]">{formatMoney(forecastMetrics.mae)}</span>
            </span>
          )}
          {forecastMetrics.mape != null && (
            <span className="inline-flex items-center gap-1 rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-2 py-1 text-[10px] text-[var(--mg-text-secondary)]">
              <span className="uppercase tracking-wider text-[var(--mg-text-muted)]">MAPE</span>
              <span className="font-bold text-[var(--mg-text-primary)]">{formatPercent(forecastMetrics.mape * 100)}</span>
            </span>
          )}
          {forecastMetrics.directionalAccuracy != null && (
            <span className="inline-flex items-center gap-1 rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-2 py-1 text-[10px] text-[var(--mg-text-secondary)]">
              <span className="uppercase tracking-wider text-[var(--mg-text-muted)]">Directional hit</span>
              <span className="font-bold text-[var(--mg-text-primary)]">
                {Math.round(forecastMetrics.directionalAccuracy * 100)}%
              </span>
            </span>
          )}
          {liveForecastQuery.isFetching && (
            <span className="text-[10px] text-[var(--mg-text-muted)]">Updating forecast…</span>
          )}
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

              {showForecastOverlayLine && forecastRegion && (
                <ReferenceArea
                  xAxisId="body"
                  x1={forecastRegion.start}
                  x2={forecastRegion.end}
                  fill="var(--mg-info)"
                  fillOpacity={0.06}
                  strokeOpacity={0}
                />
              )}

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

              {showForecastOverlayLine && (
                <Line
                  xAxisId="body"
                  type="monotone"
                  dataKey="liveForecastPrice"
                  stroke="var(--mg-info)"
                  strokeWidth={2}
                  dot={false}
                  connectNulls
                  isAnimationActive={false}
                />
              )}

              {showForecast && forecastCompatible && forecastHistoryPoints.length > 0 && (
                <Line
                  xAxisId="body"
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
                onChange={(obj: { startIndex?: number; endIndex?: number }) =>
                  setZoomRange({ start: obj.startIndex, end: obj.endIndex })
                }
              />
            </ComposedChart>
          )}
        </ResponsiveContainer>
      </div>

      {!isIntraday && showForecast && (
        <Collapse
          ghost
          activeKey={showMultiCompare ? ["multi-compare"] : []}
          onChange={(keys) => setShowMultiCompare(keys.includes("multi-compare"))}
          items={[
            {
              key: "multi-compare",
              label: (
                <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                  {tHorizon("compareHorizons")}
                </span>
              ),
              children: (
                <div className="rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/20 p-3">
                  {multiHorizonQuery.isLoading ? (
                    <div className="h-[180px] flex items-center justify-center text-xs text-[var(--mg-text-muted)]">
                      {tHorizon("loadingMultiHorizon")}
                    </div>
                  ) : multiCompareSeries.length === 0 ? (
                    <div className="h-[180px] flex items-center justify-center text-xs text-[var(--mg-text-muted)]">
                      {tHorizon("noMultiHorizonData")}
                    </div>
                  ) : (
                    <ResponsiveContainer width="100%" height={180}>
                      <LineChart data={multiCompareSeries}>
                        <CartesianGrid strokeDasharray="3 3" stroke="var(--mg-border)" />
                        <XAxis dataKey="day" tick={{ fontSize: 10 }} />
                        <YAxis tick={{ fontSize: 10 }} width={56} />
                        <Tooltip />
                        <Legend />
                        <Line type="monotone" dataKey="short" name={tHorizon("horizonTier.short")} stroke="#22c55e" dot={false} strokeWidth={2} />
                        <Line type="monotone" dataKey="medium" name={tHorizon("horizonTier.medium")} stroke="#3b82f6" dot={false} strokeWidth={2} />
                        <Line type="monotone" dataKey="long" name={tHorizon("horizonTier.long")} stroke="#a855f7" dot={false} strokeWidth={2} />
                      </LineChart>
                    </ResponsiveContainer>
                  )}
                </div>
              ),
            },
          ]}
        />
      )}

      {!isIntraday && showForecast && liveForecastQuery.data && (
        <Collapse
          ghost
          activeKey={showForecastDetail ? ["forecast-detail"] : []}
          onChange={(keys) => setShowForecastDetail(keys.includes("forecast-detail"))}
          items={[
            {
              key: "forecast-detail",
              label: (
                <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                  Forecast details
                  {forecastRegion
                    ? ` (${forecastRegion.start} → ${forecastRegion.end})`
                    : ""}
                </span>
              ),
              children: (
                <div className="rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/20 p-3">
                  <PriceForecastChart
                    data={liveForecastQuery.data as PriceForecastResponse}
                    height={240}
                  />
                </div>
              ),
            },
          ]}
        />
      )}

      {!isIntraday && showForecast && (
        <Collapse
          ghost
          activeKey={showForecastAudit ? ["forecast-audit"] : []}
          onChange={(keys) => setShowForecastAudit(keys.includes("forecast-audit"))}
          items={[
            {
              key: "forecast-audit",
              label: (
                <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                  Forecast audit ({forecastAuditRows.length} rows)
                </span>
              ),
              children: (
                <div className="max-h-[240px] overflow-auto rounded-lg border border-[var(--mg-border)]">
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
                            <tr
                              key={`${row.historicalForecastDate}-${row.historicalForecastModel}-${row.historicalForecastPrice}`}
                              className="text-[11px] text-[var(--mg-text-secondary)]"
                            >
                              <td className="px-4 py-2 text-[var(--mg-text-primary)] font-medium">
                                {formatDate(row.historicalForecastDate)}
                              </td>
                              <td className="px-3 py-2">{row.historicalForecastModel ?? "-"}</td>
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
              ),
            },
          ]}
        />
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
