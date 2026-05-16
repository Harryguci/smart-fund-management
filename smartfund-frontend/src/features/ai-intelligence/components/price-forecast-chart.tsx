"use client";

import { useMemo } from "react";
import {
  ResponsiveContainer,
  LineChart,
  Line,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ReferenceLine,
  Area,
  AreaChart,
} from "recharts";
import type { PriceForecastResponse } from "@/lib/api/price-forecasting";
import type {
  PriceForecastResponse as PredictiveForecastResponse,
  ForecastChartPoint,
} from "@/lib/api/predictive-analytics";

type ForecastPointLike = {
  date?: string;
  timestamp?: string;
  displayDate?: string;
  actualPrice?: number | null;
  predictedPrice?: number | null;
  confidenceLower?: number | null;
  confidenceUpper?: number | null;
  isForecast?: boolean;
  actual_price?: number | null;
  predicted_price?: number | null;
  confidence_lower?: number | null;
  confidence_upper?: number | null;
};

type ForecastResponseLike =
  | PriceForecastResponse
  | PredictiveForecastResponse
  | {
      current_price?: number;
      currentPrice?: number;
      generated_at?: string;
      generatedAt?: string;
      points?: ForecastPointLike[];
      predictions?: ForecastPointLike[];
      chart_data?: ForecastChartPoint[];
      chart_path?: string | null;
      chart_paths?: string[];
    };

type Props = {
  data: ForecastResponseLike;
  height?: number;
  showConfidenceInterval?: boolean;
};

type ChartDataPoint = {
  date: string;
  displayDate: string;
  actualPrice: number | null;
  predictedPrice: number | null;
  confidenceLower: number | null;
  confidenceUpper: number | null;
  isForecast: boolean;
};

type TooltipProps = {
  active?: boolean;
  payload?: Array<{ payload: ChartDataPoint }>;
  label?: string;
};

type ForecastTooltipProps = TooltipProps & {
  showConfidenceInterval: boolean;
};

function toNumber(value: unknown): number | null {
  return typeof value === "number" && Number.isFinite(value) ? value : null;
}

function getField<T>(data: ForecastResponseLike, key: string): T | undefined {
  return (data as Record<string, unknown>)[key] as T | undefined;
}

function formatDateLabel(value: string): string {
  return new Date(value).toLocaleDateString("en-US", {
    month: "short",
    day: "numeric",
  });
}

function formatMoney(value: number | null | undefined): string {
  return (value ?? 0).toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

function normalizeForecastData(data: ForecastResponseLike): ChartDataPoint[] {
  const currentPrice =
    getField<number>(data, "currentPrice") ??
    getField<number>(data, "current_price") ??
    0;

  const generatedAt =
    getField<string>(data, "generatedAt") ??
    getField<string>(data, "generated_at") ??
    new Date().toISOString();

  const chartPoints =
    getField<ForecastPointLike[]>(data, "chart_data") ??
    getField<ForecastPointLike[]>(data, "points") ??
    getField<ForecastPointLike[]>(data, "predictions") ??
    [];

  if (chartPoints.length > 0) {
    return chartPoints.map((point, index) => {
      const timestamp =
        point.timestamp ?? point.date ?? new Date(generatedAt).toISOString();
      const predicted =
        toNumber(point.predicted_price ?? point.predictedPrice) ?? currentPrice;
      const actual = toNumber(point.actual_price ?? point.actualPrice);
      const ciLower = toNumber(point.confidence_lower ?? point.confidenceLower);
      const ciUpper = toNumber(point.confidence_upper ?? point.confidenceUpper);

      return {
        date: timestamp,
        displayDate: formatDateLabel(timestamp),
        actualPrice: actual,
        predictedPrice: predicted,
        confidenceLower: ciLower,
        confidenceUpper: ciUpper,
        isForecast: point.isForecast ?? (actual == null || index > 0),
      };
    });
  }

  const generatedDate = new Date(generatedAt);
  const historicalPoints: ChartDataPoint[] = [];
  const predictionPoints: ChartDataPoint[] = [];
  const fallbackPredictions =
    getField<ForecastPointLike[]>(data, "predictions") ??
    getField<ForecastPointLike[]>(data, "points") ??
    [];

  for (let i = 7; i > 0; i--) {
    const date = new Date(generatedDate);
    date.setDate(date.getDate() - i);
    const variation = (Math.random() - 0.5) * 0.02;
    const price = currentPrice * (1 + variation);

    historicalPoints.push({
      date: date.toISOString(),
      displayDate: formatDateLabel(date.toISOString()),
      actualPrice: price,
      predictedPrice: null,
      confidenceLower: null,
      confidenceUpper: null,
      isForecast: false,
    });
  }

  fallbackPredictions.forEach((pred) => {
    const timestamp = pred.date ?? pred.timestamp ?? generatedDate.toISOString();
    const predicted =
      toNumber(pred.predictedPrice ?? pred.predicted_price) ?? currentPrice;

    predictionPoints.push({
      date: timestamp,
      displayDate: formatDateLabel(timestamp),
      actualPrice: null,
      predictedPrice: predicted,
      confidenceLower: toNumber(pred.confidenceLower ?? pred.confidence_lower),
      confidenceUpper: toNumber(pred.confidenceUpper ?? pred.confidence_upper),
      isForecast: true,
    });
  });

  return [...historicalPoints, ...predictionPoints];
}

function getForecastPoints(data: ForecastResponseLike): ChartDataPoint[] {
  const normalized = normalizeForecastData(data);
  const forecastOnly = normalized.filter((point) => point.isForecast);
  return forecastOnly.length > 0 ? forecastOnly : normalized;
}

function ForecastTooltip({
  active,
  payload,
  label,
  showConfidenceInterval,
}: ForecastTooltipProps) {
  if (active && payload && payload.length) {
    const point = payload[0]?.payload as ChartDataPoint;
    return (
      <div className="bg-[#0A0E14] border border-[var(--mg-border)] p-3 rounded-lg shadow-xl">
        <p className="text-[10px] text-[var(--mg-text-muted)] mb-1">{label}</p>
        {point.isForecast ? (
          <>
            <p className="text-sm font-semibold text-[var(--mg-accent)]">
              Predicted: ${formatMoney(point.predictedPrice)}
            </p>
            {showConfidenceInterval && (
              <>
                <p className="text-xs text-emerald-400 mt-1">
                  Upper: ${formatMoney(point.confidenceUpper)}
                </p>
                <p className="text-xs text-rose-400">
                  Lower: ${formatMoney(point.confidenceLower)}
                </p>
              </>
            )}
          </>
        ) : (
          <p className="text-sm font-semibold text-[var(--mg-text-primary)]">
            Actual: ${formatMoney(point.actualPrice)}
          </p>
        )}
      </div>
    );
  }
  return null;
}

export function PriceForecastChart({
  data,
  height = 300,
  showConfidenceInterval = true,
}: Props) {
  const chartData = useMemo(() => normalizeForecastData(data), [data]);

  return (
    <div className="w-full" style={{ height }}>
      <ResponsiveContainer width="100%" height="100%">
        <AreaChart
          data={chartData}
          margin={{ top: 10, right: 30, left: 10, bottom: 0 }}
        >
          <defs>
            <linearGradient id="colorPrediction" x1="0" y1="0" x2="0" y2="1">
              <stop
                offset="5%"
                stopColor="var(--mg-accent)"
                stopOpacity={0.3}
              />
              <stop offset="95%" stopColor="var(--mg-accent)" stopOpacity={0} />
            </linearGradient>
            <linearGradient id="colorConfidence" x1="0" y1="0" x2="0" y2="1">
              <stop
                offset="5%"
                stopColor="var(--mg-accent)"
                stopOpacity={0.1}
              />
              <stop offset="95%" stopColor="var(--mg-accent)" stopOpacity={0} />
            </linearGradient>
          </defs>
          <CartesianGrid
            strokeDasharray="3 3"
            stroke="rgba(255,255,255,0.05)"
          />
          <XAxis
            dataKey="displayDate"
            tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
            axisLine={{ stroke: "rgba(255,255,255,0.1)" }}
            tickLine={{ stroke: "rgba(255,255,255,0.1)" }}
          />
          <YAxis
            tickFormatter={(value) =>
              Number(value).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2,
              })
            }
            tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
            axisLine={{ stroke: "rgba(255,255,255,0.1)" }}
            tickLine={{ stroke: "rgba(255,255,255,0.1)" }}
            domain={["dataMin - 5%", "dataMax + 5%"]}
          />
          <Tooltip
            content={
              <ForecastTooltip
                showConfidenceInterval={showConfidenceInterval}
              />
            }
          />
          <ReferenceLine
            x={chartData.findIndex((d) => d.isForecast)}
            stroke="rgba(255,255,255,0.3)"
            strokeDasharray="5 5"
            label={{
              value: "Forecast Start",
              position: "top",
              fill: "var(--mg-text-muted)",
              fontSize: 10,
            }}
          />
          {showConfidenceInterval && (
            <>
              <Area
                type="monotone"
                dataKey="confidenceUpper"
                stroke="none"
                fill="url(#colorConfidence)"
                connectNulls
              />
              <Area
                type="monotone"
                dataKey="confidenceLower"
                stroke="none"
                fill="rgba(0,0,0,0.5)"
                connectNulls
              />
            </>
          )}
          <Area
            type="monotone"
            dataKey="actualPrice"
            stroke="var(--mg-text-primary)"
            fill="none"
            strokeWidth={2}
            dot={false}
            connectNulls
          />
          <Line
            type="monotone"
            dataKey="predictedPrice"
            stroke="var(--mg-accent)"
            strokeWidth={2}
            dot={false}
            strokeDasharray="5 5"
            connectNulls
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  );
}

// Mini version for cards/tables
export function MiniForecastSparkline({
  data,
}: {
  data: ForecastResponseLike;
}) {
  const forecastPoints = useMemo(() => getForecastPoints(data), [data]);

  const trend = useMemo(() => {
    if (forecastPoints.length < 2) return "neutral";
    const first = forecastPoints[0].predictedPrice ?? 0;
    const last = forecastPoints[forecastPoints.length - 1].predictedPrice ?? 0;
    const change = first > 0 ? ((last - first) / first) * 100 : 0;
    return change > 1 ? "up" : change < -1 ? "down" : "neutral";
  }, [forecastPoints]);

  const color =
    trend === "up" ? "#10B981" : trend === "down" ? "#F43F5E" : "#6B7280";

  return (
    <div className="w-20 h-8">
      <ResponsiveContainer width="100%" height="100%">
        <LineChart data={forecastPoints}>
          <Line
            type="monotone"
            dataKey="predictedPrice"
            stroke={color}
            strokeWidth={1.5}
            dot={false}
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}
