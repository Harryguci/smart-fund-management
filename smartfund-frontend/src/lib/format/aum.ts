import type { DashboardChartDataPoint, FundSummary } from "@/lib/api/admin/types";

export function resolveDashboardCurrency(funds: FundSummary[]): string {
  const active = funds.filter((f) => f.status === "active");
  if (active.length === 0) return "VND";

  const currencies = new Set(active.map((f) => f.currency.trim().toUpperCase()));
  if (currencies.size === 1) return active[0].currency;

  const top = [...active].sort((a, b) => (b.aum || 0) - (a.aum || 0))[0];
  return top?.currency ?? "VND";
}

export function sumActiveAum(funds: FundSummary[], currency: string): number {
  const normalized = currency.trim().toUpperCase();
  return funds
    .filter(
      (f) =>
        f.status === "active" &&
        f.currency.trim().toUpperCase() === normalized,
    )
    .reduce((sum, f) => sum + (f.aum || 0), 0);
}

export function formatAumCompact(value: number, currency: string): string {
  if (!Number.isFinite(value)) return "—";

  const normalized = currency.trim().toUpperCase() || "VND";
  const locale = normalized === "VND" ? "vi-VN" : "en-US";

  if (Math.abs(value) >= 1_000_000) {
    return new Intl.NumberFormat(locale, {
      style: "currency",
      currency: normalized,
      notation: "compact",
      maximumFractionDigits: 2,
    }).format(value);
  }

  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency: normalized,
    maximumFractionDigits: normalized === "VND" ? 0 : 2,
  }).format(value);
}

export type AumPeriodGrowth = {
  pct: number;
  baselineDate: string;
};

/** Compare latest AUM to a stable earlier point (skips near-zero test runs). */
export function computeAumPeriodGrowth(
  chartData: DashboardChartDataPoint[],
): AumPeriodGrowth | null {
  if (chartData.length < 2) return null;

  const last = chartData[chartData.length - 1];
  if (last.totalAum <= 0) return null;

  const priorPoints = chartData.slice(0, -1);
  if (priorPoints.length === 0) return null;

  const threshold = last.totalAum * 0.25;
  const baseline =
    priorPoints.find((point) => point.totalAum >= threshold) ??
    priorPoints.reduce(
      (best, point) => (point.totalAum > best.totalAum ? point : best),
      priorPoints[0],
    );

  if (baseline.totalAum <= 0) return null;

  const pct =
    ((last.totalAum - baseline.totalAum) / baseline.totalAum) * 100;
  return { pct, baselineDate: baseline.date };
}

export function formatGrowthPct(pct: number): string {
  return `${pct >= 0 ? "+" : ""}${pct.toFixed(1)}%`;
}

export type DashboardChartRange = "6M" | "1Y" | "MAX";

/** Months requested from the API so MAX can show full NAV history. */
export const DASHBOARD_CHART_MAX_MONTHS = 120;

export function monthsForDashboardChartRange(range: DashboardChartRange): number {
  switch (range) {
    case "6M":
      return 6;
    case "1Y":
      return 12;
    case "MAX":
      return DASHBOARD_CHART_MAX_MONTHS;
  }
}

function parseChartDate(date: string): Date | null {
  const parsed = new Date(`${date}T00:00:00Z`);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

export function filterChartDataByRange(
  data: DashboardChartDataPoint[],
  range: DashboardChartRange,
  now: Date = new Date(),
): DashboardChartDataPoint[] {
  if (range === "MAX" || data.length === 0) return data;

  const cutoff = new Date(now);
  cutoff.setUTCMonth(cutoff.getUTCMonth() - monthsForDashboardChartRange(range));
  cutoff.setUTCHours(0, 0, 0, 0);

  return data.filter((point) => {
    const pointDate = parseChartDate(point.date);
    return pointDate != null && pointDate >= cutoff;
  });
}
