"use client";

import {
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import type { FlowsForecastResponse } from "@/lib/api/admin/types";

type Props = {
  data: FlowsForecastResponse;
  height?: number;
};

function formatDate(ts: string): string {
  try {
    const d = new Date(ts);
    return d.toLocaleDateString(undefined, { month: "short", day: "numeric" });
  } catch {
    return ts;
  }
}

export function FlowsForecastChart({ data, height = 200 }: Props) {
  const points = data.points ?? [];
  if (points.length === 0) {
    return (
      <p className="py-4 text-center text-xs text-slate-500">
        No forecast data available.
      </p>
    );
  }

  const chartData = points.map((p) => ({
    ...p,
    displayDate: formatDate(p.timestamp),
  }));

  const allValues = points.flatMap((p) => [p.expectedNetFlow, p.p10, p.p90]);
  const minVal = Math.min(...allValues);
  const maxVal = Math.max(...allValues);
  const padding = Math.max(1, (maxVal - minVal) * 0.1) || 100;
  const domainMin = minVal - padding;
  const domainMax = maxVal + padding;

  const formatY = (v: number) =>
    v >= 1000000
      ? `${(v / 1000000).toFixed(1)}M`
      : v >= 1000
        ? `${(v / 1000).toFixed(1)}k`
        : String(v);

  return (
    <div className="w-full" style={{ height }}>
      <ResponsiveContainer width="100%" height="100%">
        <LineChart data={chartData} margin={{ top: 8, right: 8, left: 8, bottom: 8 }}>
          <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
          <XAxis dataKey="displayDate" tick={{ fontSize: 10 }} stroke="#64748b" />
          <YAxis
            domain={[domainMin, domainMax]}
            tick={{ fontSize: 10 }}
            tickFormatter={formatY}
            stroke="#64748b"
          />
          <Tooltip
            formatter={(value: number) =>
              value.toLocaleString(undefined, {
                minimumFractionDigits: 0,
                maximumFractionDigits: 0,
              })
            }
            labelFormatter={(label) => `Date: ${label}`}
            contentStyle={{
              fontSize: 12,
              borderRadius: 6,
              border: "1px solid #e2e8f0",
            }}
          />
          <Legend wrapperStyle={{ fontSize: 10 }} />
          <Line
            type="monotone"
            dataKey="expectedNetFlow"
            name="Expected"
            stroke="#0f766e"
            strokeWidth={2}
            dot={{ r: 2 }}
            connectNulls
          />
          <Line
            type="monotone"
            dataKey="p90"
            name="p90"
            stroke="#94a3b8"
            strokeWidth={1}
            strokeDasharray="4 2"
            dot={false}
            connectNulls
          />
          <Line
            type="monotone"
            dataKey="p10"
            name="p10"
            stroke="#64748b"
            strokeWidth={1}
            strokeDasharray="4 2"
            dot={false}
            connectNulls
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}
