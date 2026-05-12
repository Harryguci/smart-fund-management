"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import {
  AreaChart,
  Area,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
} from "recharts";
import { AlertTriangle, Layout } from "lucide-react";

interface DashboardChartProps {
  data: { date: string; totalAum: number }[];
  errorMessage?: string | null;
  initialRange?: string;
}

export function DashboardChart({
  data,
  errorMessage,
  initialRange = "6M",
}: DashboardChartProps) {
  const t = useTranslations("AdminDashboard");
  const [range, setRange] = React.useState(initialRange);

  const formatCurrency = (value: number) => {
    if (value >= 1e9) return `$${(value / 1e9).toFixed(2)}B`;
    if (value >= 1e6) return `$${(value / 1e6).toFixed(2)}M`;
    return `$${value.toLocaleString()}`;
  };

  const isEmpty = !data || data.length === 0;

  if (errorMessage) {
    return (
      <div className="relative w-full h-[300px] flex flex-col">
        <div className="absolute inset-0 flex flex-col items-center justify-center z-10 bg-[var(--mg-bg-subtle)]/50 backdrop-blur-[2px] rounded-2xl border border-dashed border-rose-300/50 m-4">
          <div className="bg-rose-500/10 p-3 rounded-full mb-3">
            <AlertTriangle size={24} className="text-rose-500" />
          </div>
          <h4 className="text-sm font-semibold text-[var(--mg-text-primary)]">
            {t("chartErrorTitle")}
          </h4>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-1 max-w-[260px] text-center leading-relaxed">
            {t("chartErrorDescription")}
          </p>
          <p className="mt-2 text-[11px] text-[var(--mg-text-muted)] max-w-[280px] text-center leading-relaxed">
            {errorMessage}
          </p>
        </div>

        <div className="flex-1 opacity-10 grayscale pointer-events-none p-4">
          <ResponsiveContainer width="100%" height="100%">
            <AreaChart
              data={Array.from({ length: 6 }, (_, i) => {
                const d = new Date();
                d.setMonth(d.getMonth() - (5 - i));
                return {
                  date: d.toLocaleString("en-US", { month: "short", year: "2-digit" }),
                  totalAum: 0,
                };
              })}
            >
              <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="var(--mg-border-ghost)" />
              <XAxis dataKey="date" hide />
              <YAxis hide />
              <Area
                type="monotone"
                dataKey="totalAum"
                stroke="var(--mg-text-muted)"
                fill="var(--mg-border-ghost)"
              />
            </AreaChart>
          </ResponsiveContainer>
        </div>
      </div>
    );
  }

  if (isEmpty) {
    // Generate some "empty" axis labels for the last 6 months to make it look "real" but empty
    const fallbackData = Array.from({ length: 6 }, (_, i) => {
      const d = new Date();
      d.setMonth(d.getMonth() - (5 - i));
      return {
        date: d.toLocaleString("en-US", { month: "short", year: "2-digit" }),
        totalAum: 0,
      };
    });

    return (
      <div className="relative w-full h-[300px] flex flex-col">
        <div className="absolute inset-0 flex flex-col items-center justify-center z-10 bg-[var(--mg-bg-subtle)]/50 backdrop-blur-[2px] rounded-2xl border border-dashed border-[var(--mg-border-ghost)] m-4">
          <div className="bg-[var(--mg-surface-hover)] p-3 rounded-full mb-3">
            <Layout size={24} className="text-[var(--mg-text-muted)]" />
          </div>
          <h4 className="text-sm font-semibold text-[var(--mg-text-primary)]">
            {t("chartEmptyTitle")}
          </h4>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-1 max-w-[240px] text-center leading-relaxed">
            {t("chartEmptyDescription")}
          </p>
        </div>

        <div className="flex-1 opacity-20 grayscale pointer-events-none p-4">
          <ResponsiveContainer width="100%" height="100%">
            <AreaChart data={fallbackData}>
              <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="var(--mg-border-ghost)" />
              <XAxis dataKey="date" hide />
              <YAxis hide />
              <Area
                type="monotone"
                dataKey="totalAum"
                stroke="var(--mg-text-muted)"
                fill="var(--mg-border-ghost)"
              />
            </AreaChart>
          </ResponsiveContainer>
        </div>
      </div>
    );
  }

  // If we have data, format dates for better display
  const chartData = data.map((d) => ({
    ...d,
    formattedDate: d.date, // Assuming the API already returns a good format, otherwise format here
  }));

  return (
    <div className="w-full h-[300px] mt-5">
      <ResponsiveContainer width="100%" height="100%">
        <AreaChart data={chartData} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
          <defs>
            <linearGradient id="colorAum" x1="0" y1="0" x2="0" y2="1">
              <stop offset="5%" stopColor="var(--mg-accent-start)" stopOpacity={0.3} />
              <stop offset="95%" stopColor="var(--mg-accent-start)" stopOpacity={0} />
            </linearGradient>
          </defs>
          <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="var(--mg-border-ghost)" />
          <XAxis
            dataKey="date"
            axisLine={false}
            tickLine={false}
            tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
            dy={10}
            minTickGap={30}
          />
          <YAxis
            axisLine={false}
            tickLine={false}
            tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
            tickFormatter={formatCurrency}
          />
          <Tooltip
            contentStyle={{
              backgroundColor: "var(--mg-bg-elevated)",
              borderColor: "var(--mg-border-strong)",
              borderRadius: "12px",
              boxShadow: "var(--mg-shadow-float)",
              fontSize: "12px",
            }}
            itemStyle={{ color: "var(--mg-text-primary)", fontWeight: "600" }}
            labelStyle={{ color: "var(--mg-text-secondary)", marginBottom: "4px" }}
            formatter={(value: number) => [formatCurrency(value), t("kpiTotalAum")]}
          />
          <Area
            type="monotone"
            dataKey="totalAum"
            stroke="var(--mg-accent-start)"
            strokeWidth={3}
            fillOpacity={1}
            fill="url(#colorAum)"
            animationDuration={1500}
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  );
}
