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
import { requireFinanceSession } from "@/lib/auth/session";
import { getFundsSummary, getAdminDashboardChart } from "@/lib/api/admin/funds";
import { getAuditStream } from "@/lib/api/admin/audit";
import { getAlertEvents } from "@/lib/api/market-data";
import { getComplianceBreaches } from "@/lib/api/admin/compliance";
import type { FundSummary, ComplianceBreach } from "@/lib/api/admin/types";

function formatRelativeTime(dateString: string) {
  const date = new Date(dateString);
  const now = new Date();
  const diffInSeconds = Math.floor((now.getTime() - date.getTime()) / 1000);

  if (diffInSeconds < 60) return "just now";

  const diffInMinutes = Math.floor(diffInSeconds / 60);
  if (diffInMinutes < 60) return `${diffInMinutes}m ago`;

  const diffInHours = Math.floor(diffInMinutes / 60);
  if (diffInHours < 24) return `${diffInHours}h ago`;

  const diffInDays = Math.floor(diffInHours / 24);
  if (diffInDays < 30) return `${diffInDays}d ago`;

  const diffInMonths = Math.floor(diffInDays / 30);
  return `${diffInMonths}mo ago`;
}

function buildSvgPath(
  data: { date: string; totalAum: number }[],
  width: number,
  height: number,
  paddingY: number,
) {
  if (!data || data.length === 0) return "";
  if (data.length === 1) return `M0 ${height / 2} L${width} ${height / 2}`;

  const minAum = Math.min(...data.map((d) => d.totalAum));
  const maxAum = Math.max(...data.map((d) => d.totalAum));

  const range = maxAum - minAum || 1;
  const usableHeight = height - paddingY * 2;

  const points = data.map((d, i) => {
    const x = (i / (data.length - 1)) * width;
    const y =
      height - paddingY - ((d.totalAum - minAum) / range) * usableHeight;
    return { x, y };
  });

  let path = `M${points[0].x} ${points[0].y}`;
  for (let i = 1; i < points.length; i++) {
    const prev = points[i - 1];
    const curr = points[i];
    const cp1x = prev.x + (curr.x - prev.x) / 2;
    const cp1y = prev.y;
    const cp2x = curr.x - (curr.x - prev.x) / 2;
    const cp2y = curr.y;
    path += ` C${cp1x} ${cp1y}, ${cp2x} ${cp2y}, ${curr.x} ${curr.y}`;
  }
  return path;
}

function formatCurrency(value: number) {
  if (value >= 1e9) return `$${(value / 1e9).toFixed(2)}B`;
  if (value >= 1e6) return `$${(value / 1e6).toFixed(2)}M`;
  return `$${value.toLocaleString()}`;
}

export default async function AdminDashboardPage() {
  const t = await getTranslations("AdminDashboard");
  const session = await requireFinanceSession();
  const accessToken = session.accessToken as string;

  // Fetch real data
  const [funds, chartData, allAlerts, allActivities, breaches] =
    await Promise.all([
      getFundsSummary(accessToken).catch(() => [] as FundSummary[]),
      getAdminDashboardChart(6, accessToken).catch(() => []),
      getAlertEvents(accessToken, { limit: 5 }).catch(() => []),
      getAuditStream(accessToken).catch(() => []),
      getComplianceBreaches(accessToken).catch(() => [] as ComplianceBreach[]),
    ]);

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

  const hasChartData = chartData.length > 0;
  const svgPath = hasChartData ? buildSvgPath(chartData, 820, 300, 40) : "";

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
                6M
              </span>
              <span className="px-2 py-1 text-[var(--mg-text-muted)]">1Y</span>
              <span className="px-2 py-1 text-[var(--mg-text-muted)]">
                {t("rangeMax")}
              </span>
            </div>
          </div>

          <div className="mt-5 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] p-4">
            {!hasChartData ? (
              <div className="flex flex-col items-center justify-center h-[300px] text-center px-6">
                <TrendingUp
                  size={36}
                  className="text-[var(--mg-text-muted)] mb-3 opacity-40"
                />
                <p className="text-sm font-semibold text-[var(--mg-text-muted)]">
                  {t("chartEmptyTitle")}
                </p>
                <p className="text-xs text-[var(--mg-text-muted)] mt-1 opacity-70 max-w-xs">
                  {t("chartEmptyDescription")}
                </p>
              </div>
            ) : (
              <>
                <svg
                  viewBox="0 0 820 300"
                  className="w-full h-[300px]"
                  role="img"
                  aria-label={t("chartAria")}
                >
                  <defs>
                    <linearGradient
                      id="lineStrokeAdmin"
                      x1="0"
                      y1="0"
                      x2="1"
                      y2="0"
                    >
                      <stop offset="0%" stopColor="var(--mg-accent-end)" />
                      <stop offset="100%" stopColor="var(--mg-accent-start)" />
                    </linearGradient>
                  </defs>
                  <g stroke="var(--mg-border-ghost)" strokeWidth="1">
                    <line x1="0" y1="240" x2="820" y2="240" />
                    <line x1="0" y1="180" x2="820" y2="180" />
                    <line x1="0" y1="120" x2="820" y2="120" />
                    <line x1="0" y1="60" x2="820" y2="60" />
                  </g>
                  <path
                    d={svgPath}
                    fill="none"
                    stroke="url(#lineStrokeAdmin)"
                    strokeWidth="3"
                    strokeLinecap="round"
                  />
                </svg>
                <div className="mt-2 flex justify-between text-[11px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)] px-1">
                  <span>{chartData[0].date}</span>
                  <span>
                    {chartData[Math.floor(chartData.length / 2)]?.date}
                  </span>
                  <span>{chartData[chartData.length - 1].date}</span>
                </div>
              </>
            )}
          </div>
        </div>

        <div className="space-y-4">
          <aside className="rounded-2xl bg-black text-white p-5 shadow-[var(--mg-shadow-float)]">
            <div className="flex items-center gap-2 text-xs uppercase tracking-[0.14em] text-white/80 font-semibold">
              <AlertTriangle size={13} className="text-rose-300" />
              {t("urgentAlerts")}
            </div>
            <div className="mt-4 space-y-3">
              {alerts.length === 0 ? (
                <p className="text-xs text-white/50">
                  {t("noAlerts", {
                    defaultValue: "No urgent alerts at this time.",
                  })}
                </p>
              ) : (
                alerts.map((item) => (
                  <article
                    key={item.id}
                    className="rounded-xl bg-white/8 border border-white/10 p-4"
                  >
                    <div className="flex items-start justify-between gap-2">
                      <p className="text-[11px] font-bold uppercase tracking-[0.12em] text-white/90">
                        {item.symbol} {item.condition}
                      </p>
                      <span className="text-[10px] text-white/50 whitespace-nowrap">
                        {formatRelativeTime(item.triggeredAt)}
                      </span>
                    </div>
                    <p className="mt-2 text-xs text-white/80 leading-relaxed">
                      Threshold: {item.threshold}, Trigger Price:{" "}
                      {item.triggerPrice}
                    </p>
                    <button
                      type="button"
                      className="mt-3 text-[10px] uppercase tracking-[0.12em] font-semibold text-white/90 underline underline-offset-2"
                    >
                      VIEW DETAILS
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
                      {formatRelativeTime(item.timestamp)}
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
