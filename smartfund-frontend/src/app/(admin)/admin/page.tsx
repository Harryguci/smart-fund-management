import { getTranslations } from "next-intl/server";
import {
  AlertTriangle,
  CheckCircle2,
  Clock3,
  Layers,
  TrendingUp,
  TrendingDown,
  Minus,
} from "lucide-react";
import { getSession } from "@/lib/auth/session";
import { getFundsSummary, getAdminDashboardChart } from "@/lib/api/admin/funds";
import { getAuditStream } from "@/lib/api/admin/audit";
import { getAlertEvents } from "@/lib/api/market-data";
import { getComplianceBreaches } from "@/lib/api/admin/compliance";
import { DashboardChart } from "@/features/admin-ops/components/admin-dashboard-chart";
import type { FundSummary, ComplianceBreach } from "@/lib/api/admin/types";

function formatRelativeTime(
  t: (key: string, values?: Record<string, string | number>) => string,
  dateString: string,
) {
  const date = new Date(dateString);
  const now = new Date();
  const diffInSeconds = Math.floor((now.getTime() - date.getTime()) / 1000);

  if (diffInSeconds < 60) return t("relativeTimeJustNow");

  const diffInMinutes = Math.floor(diffInSeconds / 60);
  if (diffInMinutes < 60) return t("relativeTimeMinutesAgo", { count: diffInMinutes });

  const diffInHours = Math.floor(diffInMinutes / 60);
  if (diffInHours < 24) return t("relativeTimeHoursAgo", { count: diffInHours });

  const diffInDays = Math.floor(diffInHours / 24);
  if (diffInDays < 30) return t("relativeTimeDaysAgo", { count: diffInDays });

  const diffInMonths = Math.floor(diffInDays / 30);
  return t("relativeTimeMonthsAgo", { count: diffInMonths });
}


function formatCurrency(value: number) {
  if (value >= 1e9) return `$${(value / 1e9).toFixed(2)}B`;
  if (value >= 1e6) return `$${(value / 1e6).toFixed(2)}M`;
  return `$${value.toLocaleString()}`;
}

export default async function AdminDashboardPage() {
  const t = await getTranslations("AdminDashboard");
  const session = await getSession();
  const accessToken = session?.accessToken as string | undefined;

  const emptyChart = {
    data: [] as Awaited<ReturnType<typeof getAdminDashboardChart>>,
    error: null as string | null,
  };

  const [funds, chartResult, allAlerts, allActivities, breaches] = accessToken
    ? await Promise.all([
        getFundsSummary(accessToken).catch(() => [] as FundSummary[]),
        getAdminDashboardChart(6, accessToken).then(
          (data) => ({ data, error: null as string | null }),
          (error: unknown) => ({
            data: [] as Awaited<ReturnType<typeof getAdminDashboardChart>>,
            error: error instanceof Error ? error.message : t("chartErrorFallback"),
          }),
        ),
        getAlertEvents(accessToken, { limit: 5 }).catch(() => []),
        getAuditStream(accessToken, { limit: 4 }).catch(() => []),
        getComplianceBreaches(accessToken).catch(() => [] as ComplianceBreach[]),
      ])
    : [[], emptyChart, [], [], []];

  const chartData = chartResult.data;
  const chartError = chartResult.error;

  const totalAum = funds.reduce((sum, f) => sum + (f.aum || 0), 0);
  const activeFunds = funds.filter((f) => f.status === "active").length;
  const pendingFunds = funds.filter((f) => f.status === "pending").length;

  // Compute monthly growth from chartData
  let monthlyGrowthValue = "+0.0%";
  let GrowthIcon = Minus;
  if (chartData.length >= 2) {
    const firstAum = chartData[0].totalAum;
    const lastAum = chartData[chartData.length - 1].totalAum;
    if (firstAum > 0) {
      const pct = ((lastAum - firstAum) / firstAum) * 100;
      monthlyGrowthValue = `${pct >= 0 ? "+" : ""}${pct.toFixed(1)}%`;
      GrowthIcon = pct > 0 ? TrendingUp : pct < 0 ? TrendingDown : Minus;
    }
  }

  // Compute AUM change vs previous month for meta
  let aumChangeStr = t("kpiMetaAum");
  if (chartData.length >= 2 && chartData[0].totalAum > 0) {
    const firstAum = chartData[0].totalAum;
    const lastAum = chartData[chartData.length - 1].totalAum;
    const pctChange = ((lastAum - firstAum) / firstAum) * 100;
    aumChangeStr = `${pctChange >= 0 ? "+" : ""}${pctChange.toFixed(1)}% vs ${chartData[0].date}`;
  } else if (chartData.length === 0) {
    aumChangeStr = "0.0% vs LY";
  }

  const alerts = allAlerts.slice(0, 3);
  const activities = allActivities.slice(0, 4);

  const KPI_ITEMS = [
    {
      label: t("kpiTotalAum"),
      value: formatCurrency(totalAum),
      meta: aumChangeStr,
      icon: Layers,
    },
    {
      label: t("kpiActiveFunds"),
      value: activeFunds.toString(),
      meta:
        pendingFunds > 0
          ? `${pendingFunds} ${pendingFunds === 1 ? t("kpiPendingSingular") : t("kpiPendingPlural")}`
          : t("kpiMetaFunds"),
      icon: Clock3,
    },
    {
      label: t("kpiMonthlyGrowth"),
      value: monthlyGrowthValue,
      meta: t("kpiMetaGrowth"),
      icon: GrowthIcon,
    },
  ];

  // Build distribution items from top funds by AUM
  const sortedFunds = [...funds]
    .filter((f) => f.status === "active")
    .sort((a, b) => (b.aum || 0) - (a.aum || 0))
    .slice(0, 4);
  const DISTRIBUTION_ITEMS = sortedFunds.map((f) => ({
    name: f.name,
    value: formatCurrency(f.aum || 0),
    delta:
      f.aumChange1d != null
        ? `${f.aumChange1d >= 0 ? "+" : ""}${f.aumChange1d.toFixed(1)}%`
        : "0.0%",
  }));
  // Pad with placeholder if fewer than 4 active funds
  while (DISTRIBUTION_ITEMS.length < 4) {
    const idx = DISTRIBUTION_ITEMS.length + 1;
    DISTRIBUTION_ITEMS.push({
      name: t("distPlaceholder", { index: idx }),
      value: "$0",
      delta: "0.0%",
    });
  }

  // Compute compliance severity counts for legend
  const lowCount = breaches.filter(
    (b) => b.severity === "low" && b.status !== "closed",
  ).length;
  const medCount = breaches.filter(
    (b) =>
      (b.severity === "medium" || b.severity === "high") &&
      b.status !== "closed",
  ).length;
  const criticalCount = breaches.filter(
    (b) => b.severity === "critical" && b.status !== "closed",
  ).length;

  const LEGEND_ITEMS = [
    {
      label: t("legendOptimal", { count: lowCount }),
      tone: "bg-emerald-400",
    },
    {
      label: t("legendWatch", { count: medCount }),
      tone: "bg-amber-300",
    },
    {
      label: t("legendRisk", { count: criticalCount }),
      tone: "bg-rose-400",
    },
  ];


  return (
    <section className="space-y-7 lg:space-y-8">
      <div className="space-y-1">
        <h2 className="text-[34px] leading-tight font-bold text-[var(--mg-text-primary)] tracking-[-0.02em]">
          {t("title")}
        </h2>
        <p className="text-sm lg:text-[15px] text-[var(--mg-text-secondary)] max-w-3xl">
          {t("subtitle")}
        </p>
      </div>

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        {KPI_ITEMS.map((item) => {
          const Icon = item.icon;
          return (
            <article
              key={item.label}
              className="mg-card p-5 rounded-2xl border-[var(--mg-border-ghost)] min-h-[124px]"
            >
              <div className="flex items-start justify-between">
                <p className="text-[10px] uppercase tracking-[0.14em] text-[var(--mg-text-muted)] font-semibold">
                  {item.label}
                </p>
                <Icon
                  size={14}
                  className="text-[var(--mg-text-muted)] mt-0.5"
                />
              </div>
              <p className="mt-4 text-[34px] leading-none font-bold mg-kpi text-[var(--mg-text-primary)]">
                {item.value}
              </p>
              <p className="mt-3 text-xs text-[var(--mg-text-secondary)] flex items-center gap-1.5">
                <CheckCircle2 size={12} className="text-emerald-500" />
                {item.meta}
              </p>
            </article>
          );
        })}
      </div>

      <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_340px] 2xl:grid-cols-[minmax(0,1fr)_360px]">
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
            <div className="inline-flex items-center border border-[var(--mg-border-ghost)] rounded-xl p-1 text-xs">
              <span className="px-2 py-1 rounded-md bg-[var(--mg-surface-hover)] text-[var(--mg-text-primary)]">
                {t("range6M")}
              </span>
              <span className="px-2 py-1 text-[var(--mg-text-muted)]">
                {t("range1Y")}
              </span>
              <span className="px-2 py-1 text-[var(--mg-text-muted)]">
                {t("rangeMax")}
              </span>
            </div>
          </div>

          <div className="mt-5 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] p-4 overflow-hidden">
            <DashboardChart data={chartData} errorMessage={chartError} />
          </div>
        </div>

        <div className="space-y-4">
          <aside className="rounded-2xl mg-callout p-5 shadow-[var(--mg-shadow-float)]">
            <div className="flex items-center gap-2 text-xs uppercase tracking-[0.14em] text-[var(--mg-text-secondary)] font-semibold">
              <AlertTriangle size={13} className="text-rose-300" />
              {t("urgentAlerts")}
            </div>
            <div className="mt-4 space-y-3">
              {alerts.length === 0 ? (
                <p className="text-xs text-[var(--mg-text-muted)]">
                  {t("noAlerts", {
                    defaultValue: "No urgent alerts at this time.",
                  })}
                </p>
              ) : (
                alerts.map((item) => (
                  <article
                    key={item.id}
                    className="rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] p-4"
                  >
                    <div className="flex items-start justify-between gap-2">
                      <p className="text-[11px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-secondary)]">
                        {item.symbol} {item.condition}
                      </p>
                      <span className="text-[10px] text-[var(--mg-text-muted)] whitespace-nowrap">
                        {formatRelativeTime(t, item.triggeredAt)}
                      </span>
                    </div>
                    <p className="mt-2 text-xs text-[var(--mg-text-secondary)] leading-relaxed">
                      Threshold: {item.threshold}, Trigger Price:{" "}
                      {item.triggerPrice}
                    </p>
                    <button
                      type="button"
                      className="mt-3 text-[10px] uppercase tracking-[0.12em] font-semibold text-[var(--mg-text-secondary)] underline underline-offset-2"
                    >
                      {t("viewDetails")}
                    </button>
                  </article>
                ))
              )}
            </div>
          </aside>

          <aside className="mg-card rounded-2xl p-5">
            <div className="flex items-center justify-between">
              <h4 className="text-xs uppercase tracking-[0.14em] font-semibold text-[var(--mg-text-muted)]">
                {t("recentActivity")}
              </h4>
              <Clock3 size={14} className="text-[var(--mg-text-muted)]" />
            </div>
            <div className="mt-4 space-y-4">
              {activities.length === 0 ? (
                <p className="text-xs text-[var(--mg-text-muted)]">
                  {t("noActivity", { defaultValue: "No recent activity." })}
                </p>
              ) : (
                activities.map((item) => (
                  <article key={item.id} className="relative pl-4">
                    <span className="absolute left-0 top-1.5 w-1.5 h-1.5 rounded-full bg-[var(--mg-border-strong)]" />
                    <p className="text-sm font-semibold text-[var(--mg-text-primary)]">
                      {item.action} {item.entityType}
                    </p>
                    <p className="mt-1 text-xs text-[var(--mg-text-secondary)] leading-relaxed">
                      {item.details}
                    </p>
                    <p className="mt-1 text-[10px] uppercase tracking-[0.08em] text-[var(--mg-text-muted)]">
                      {formatRelativeTime(t, item.timestamp)}
                    </p>
                  </article>
                ))
              )}
            </div>
            <button
              type="button"
              className="mt-6 w-full py-2.5 rounded-xl border border-[var(--mg-border-ghost)] text-[11px] font-semibold uppercase tracking-[0.12em] text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)] transition-colors"
            >
              {t("viewFullAudit")}
            </button>
          </aside>
        </div>
      </div>

      <section className="mg-card rounded-2xl p-5 lg:p-6">
        <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
          <h3 className="text-[20px] font-semibold text-[var(--mg-text-primary)] tracking-[-0.01em]">
            {t("healthTitle")}
          </h3>
          <div className="flex flex-wrap items-center gap-4">
            {LEGEND_ITEMS.map((item) => (
              <span
                key={item.label}
                className="inline-flex items-center gap-1.5 text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)] font-semibold"
              >
                <span className={`w-2 h-2 rounded-full ${item.tone}`} />
                {item.label}
              </span>
            ))}
          </div>
        </div>
        <div className="mt-5 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
          {DISTRIBUTION_ITEMS.map((item) => {
            const isPositive = item.delta.startsWith("+");
            return (
              <article
                key={item.name}
                className="rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4"
              >
                <p className="text-[10px] uppercase tracking-[0.1em] text-[var(--mg-text-muted)] font-semibold">
                  {item.name}
                </p>
                <div className="mt-3 flex items-end justify-between gap-2">
                  <p className="text-[30px] leading-none font-bold mg-kpi text-[var(--mg-text-primary)]">
                    {item.value}
                  </p>
                  <span
                    className={`text-xs font-semibold ${isPositive ? "text-emerald-500" : "text-rose-500"}`}
                  >
                    {item.delta}
                  </span>
                </div>
              </article>
            );
          })}
        </div>
      </section>
    </section>
  );
}
