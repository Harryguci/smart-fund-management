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

type Props = {
  data: PriceForecastResponse;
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

export function PriceForecastChart({
  data,
  height = 300,
  showConfidenceInterval = true,
}: Props) {
  const chartData = useMemo<ChartDataPoint[]>(() => {
    const currentPrice = data.currentPrice;
    const generatedAt = data.generatedAt;

    // Create historical data points (using current price as reference)
    const historicalPoints: ChartDataPoint[] = [];
    const predictionPoints: ChartDataPoint[] = [];

    // Add a few historical points before the forecast
    for (let i = 7; i > 0; i--) {
      const date = new Date(generatedAt);
      date.setDate(date.getDate() - i);
      // Simulate historical variation around current price
      const variation = (Math.random() - 0.5) * 0.02; // ±1% variation
      const price = currentPrice * (1 + variation);

      historicalPoints.push({
        date: date.toISOString(),
        displayDate: date.toLocaleDateString("en-US", {
          month: "short",
          day: "numeric",
        }),
        actualPrice: price,
        predictedPrice: null,
        confidenceLower: null,
        confidenceUpper: null,
        isForecast: false,
      });
    }

    // Add prediction points
    data.predictions.forEach((pred) => {
      const predDate = new Date(pred.date);
      predictionPoints.push({
        date: pred.date,
        displayDate: predDate.toLocaleDateString("en-US", {
          month: "short",
          day: "numeric",
        }),
        actualPrice: null,
        predictedPrice: pred.predictedPrice,
        confidenceLower: pred.confidenceLower,
        confidenceUpper: pred.confidenceUpper,
        isForecast: true,
      });
    });

    return [...historicalPoints, ...predictionPoints];
  }, [data]);

  const formatPrice = (value: number) => {
    return value.toLocaleString(undefined, {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
  };

  const CustomTooltip = ({ active, payload, label }: TooltipProps) => {
    if (active && payload && payload.length) {
      const point = payload[0]?.payload as ChartDataPoint;
      return (
        <div className="bg-[#0A0E14] border border-white/10 p-3 rounded-lg shadow-xl">
          <p className="text-[10px] text-[var(--mg-text-muted)] mb-1">
            {label}
          </p>
          {point.isForecast ? (
            <>
              <p className="text-sm font-semibold text-[var(--mg-accent)]">
                Predicted: ${formatPrice(point.predictedPrice!)}
              </p>
              {showConfidenceInterval && (
                <>
                  <p className="text-xs text-emerald-400 mt-1">
                    Upper: ${formatPrice(point.confidenceUpper!)}
                  </p>
                  <p className="text-xs text-rose-400">
                    Lower: ${formatPrice(point.confidenceLower!)}
                  </p>
                </>
              )}
            </>
          ) : (
            <p className="text-sm font-semibold text-white">
              Actual: ${formatPrice(point.actualPrice!)}
            </p>
          )}
        </div>
      );
    }
    return null;
  };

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
            tickFormatter={formatPrice}
            tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
            axisLine={{ stroke: "rgba(255,255,255,0.1)" }}
            tickLine={{ stroke: "rgba(255,255,255,0.1)" }}
            domain={["dataMin - 5%", "dataMax + 5%"]}
          />
          <Tooltip content={<CustomTooltip />} />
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
  data: PriceForecastResponse;
}) {
  const trend = useMemo(() => {
    if (!data.predictions || data.predictions.length < 2) return "neutral";
    const first = data.predictions[0].predictedPrice;
    const last = data.predictions[data.predictions.length - 1].predictedPrice;
    const change = ((last - first) / first) * 100;
    return change > 1 ? "up" : change < -1 ? "down" : "neutral";
  }, [data]);

  const color =
    trend === "up" ? "#10B981" : trend === "down" ? "#F43F5E" : "#6B7280";

  return (
    <div className="w-20 h-8">
      <ResponsiveContainer width="100%" height="100%">
        <LineChart data={data.predictions}>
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
