"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { DashboardChart } from "@/features/admin-ops/components/admin-dashboard-chart";
import type { DashboardChartDataPoint } from "@/lib/api/admin/types";
import {
  filterChartDataByRange,
  type DashboardChartRange,
} from "@/lib/format/aum";

const RANGE_OPTIONS: DashboardChartRange[] = ["6M", "1Y", "MAX"];

const RANGE_LABEL_KEYS: Record<DashboardChartRange, "range6M" | "range1Y" | "rangeMax"> =
  {
    "6M": "range6M",
    "1Y": "range1Y",
    MAX: "rangeMax",
  };

interface AdminDashboardChartPanelProps {
  data: DashboardChartDataPoint[];
  errorMessage?: string | null;
  currency: string;
  initialRange?: DashboardChartRange;
}

export function AdminDashboardChartPanel({
  data,
  errorMessage,
  currency,
  initialRange = "6M",
}: AdminDashboardChartPanelProps) {
  const t = useTranslations("AdminDashboard");
  const [range, setRange] = React.useState<DashboardChartRange>(initialRange);

  const chartData = React.useMemo(
    () => filterChartDataByRange(data, range),
    [data, range],
  );

  return (
    <div className="mg-card p-6 rounded-2xl">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h3 className="text-[28px] leading-tight font-semibold text-[var(--mg-text-primary)] tracking-[-0.015em]">
            {t("chartTitle")}
          </h3>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
            {t("chartSubtitle")}
          </p>
        </div>
        <div
          className="inline-flex items-center border border-[var(--mg-border-ghost)] rounded-xl p-1 text-xs"
          role="group"
          aria-label={t("chartRangeLabel")}
        >
          {RANGE_OPTIONS.map((option) => {
            const selected = range === option;
            return (
              <button
                key={option}
                type="button"
                aria-pressed={selected}
                onClick={() => setRange(option)}
                className={`px-2 py-1 rounded-md transition-colors ${
                  selected
                    ? "bg-[var(--mg-surface-hover)] text-[var(--mg-text-primary)]"
                    : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)]"
                }`}
              >
                {t(RANGE_LABEL_KEYS[option])}
              </button>
            );
          })}
        </div>
      </div>

      <div className="mt-5 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] p-4 overflow-hidden">
        <DashboardChart
          data={chartData}
          errorMessage={errorMessage}
          currency={currency}
        />
      </div>
    </div>
  );
}
