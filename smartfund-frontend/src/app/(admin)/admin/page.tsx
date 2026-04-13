import { AlertTriangle, CheckCircle2, Clock3, Layers, TrendingUp } from "lucide-react";

const KPI_ITEMS = [
  { label: "Total AUM", value: "$4.82B", meta: "+12.4% vs LY", icon: Layers },
  { label: "Active Funds", value: "142", meta: "8 Pending Review", icon: Clock3 },
  { label: "Monthly Growth", value: "3.24%", meta: "Above Target", icon: TrendingUp },
];

const ALERT_ITEMS = [
  {
    title: "Margin Call",
    time: "14m ago",
    body: "Alpha Ventures fund dropped below maintenance margin ($12.4M required).",
    action: "Initiate Wire Transfer",
  },
  {
    title: "Compliance Breach",
    time: "2h ago",
    body: "Sector exposure in 'Renewables' exceeded 25% hard limit in Portfolio X-7.",
    action: "Rebalance Portfolio",
  },
];

const ACTIVITY_ITEMS = [
  {
    title: "Administrative Change",
    body: "L. Thompson updated Risk Profile for Global Diversified II.",
    time: "Today, 10:42 AM",
  },
  {
    title: "Fee Revision",
    body: "Performance fee updated to 18% for Institutional Tier B.",
    time: "Today, 09:15 AM",
  },
  {
    title: "Document Uploaded",
    body: "Q2 Regulatory Filing complete for all active European funds.",
    time: "Yesterday, 04:30 PM",
  },
];

const DISTRIBUTION_ITEMS = [
  { name: "Alpha Select I", value: "$842M", delta: "+0.4%" },
  { name: "Liquid Tech", value: "$1.2B", delta: "+1.8%" },
  { name: "Emerging Asia", value: "$420M", delta: "-2.4%" },
  { name: "Margin Leveraged II", value: "$156M", delta: "-14.2%" },
];

const LEGEND_ITEMS = [
  { label: "Optimal (92)", tone: "bg-emerald-400" },
  { label: "Watchlist (42)", tone: "bg-amber-300" },
  { label: "High Risk (8)", tone: "bg-rose-400" },
];

export default function AdminDashboardPage() {
  return (
    <section className="space-y-7 lg:space-y-8">
      <div className="space-y-1">
        <h2 className="text-[34px] leading-tight font-bold text-[var(--mg-text-primary)] tracking-[-0.02em]">
          Fund Management
        </h2>
        <p className="text-sm lg:text-[15px] text-[var(--mg-text-secondary)] max-w-3xl">
          Global Portfolio Overview - Real-time performance metrics and liquidity monitoring for institutional alpha tier accounts.
        </p>
      </div>

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        {KPI_ITEMS.map((item) => {
          const Icon = item.icon;
          return (
            <article key={item.label} className="mg-card p-5 rounded-2xl border-[var(--mg-border-ghost)] min-h-[124px]">
              <div className="flex items-start justify-between">
                <p className="text-[10px] uppercase tracking-[0.14em] text-[var(--mg-text-muted)] font-semibold">{item.label}</p>
                <Icon size={14} className="text-[var(--mg-text-muted)] mt-0.5" />
              </div>
              <p className="mt-4 text-[34px] leading-none font-bold mg-kpi text-[var(--mg-text-primary)]">{item.value}</p>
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
                Portfolio Performance Timeline
              </h3>
              <p className="text-xs text-[var(--mg-text-secondary)] mt-1">Weighted average of all active equity funds</p>
            </div>
            <div className="inline-flex items-center border border-[var(--mg-border-ghost)] rounded-xl p-1 text-xs">
              <span className="px-2 py-1 rounded-md bg-[var(--mg-surface-hover)] text-[var(--mg-text-primary)]">1Y</span>
              <span className="px-2 py-1 text-[var(--mg-text-muted)]">5Y</span>
              <span className="px-2 py-1 text-[var(--mg-text-muted)]">MAX</span>
            </div>
          </div>

          <div className="mt-5 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] p-4">
            <svg viewBox="0 0 820 300" className="w-full h-[300px]" role="img" aria-label="Performance line chart">
              <defs>
                <linearGradient id="lineStrokeAdmin" x1="0" y1="0" x2="1" y2="0">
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
                d="M0 250 C90 220, 160 270, 240 238 S370 120, 450 130 S560 165, 640 118 S760 18, 820 34"
                fill="none"
                stroke="url(#lineStrokeAdmin)"
                strokeWidth="3"
                strokeLinecap="round"
              />
            </svg>
            <div className="mt-2 flex justify-between text-[11px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)] px-1">
              <span>Jan 23</span>
              <span>Jun 23</span>
              <span>Dec 23</span>
              <span>May 24</span>
            </div>
          </div>
        </div>

        <div className="space-y-4">
          <aside className="rounded-2xl bg-black text-white p-5 shadow-[var(--mg-shadow-float)]">
            <div className="flex items-center gap-2 text-xs uppercase tracking-[0.14em] text-white/80 font-semibold">
              <AlertTriangle size={13} className="text-rose-300" />
              Urgent Alerts
            </div>
            <div className="mt-4 space-y-3">
              {ALERT_ITEMS.map((item) => (
                <article key={item.title} className="rounded-xl bg-white/8 border border-white/10 p-4">
                  <div className="flex items-start justify-between gap-2">
                    <p className="text-[11px] font-bold uppercase tracking-[0.12em] text-white/90">{item.title}</p>
                    <span className="text-[10px] text-white/50 whitespace-nowrap">{item.time}</span>
                  </div>
                  <p className="mt-2 text-xs text-white/80 leading-relaxed">{item.body}</p>
                  <button type="button" className="mt-3 text-[10px] uppercase tracking-[0.12em] font-semibold text-white/90 underline underline-offset-2">
                    {item.action}
                  </button>
                </article>
              ))}
            </div>
          </aside>

          <aside className="mg-card rounded-2xl p-5">
            <div className="flex items-center justify-between">
              <h4 className="text-xs uppercase tracking-[0.14em] font-semibold text-[var(--mg-text-muted)]">Recent Activity</h4>
              <Clock3 size={14} className="text-[var(--mg-text-muted)]" />
            </div>
            <div className="mt-4 space-y-4">
              {ACTIVITY_ITEMS.map((item) => (
                <article key={item.title} className="relative pl-4">
                  <span className="absolute left-0 top-1.5 w-1.5 h-1.5 rounded-full bg-[var(--mg-border-strong)]" />
                  <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{item.title}</p>
                  <p className="mt-1 text-xs text-[var(--mg-text-secondary)] leading-relaxed">{item.body}</p>
                  <p className="mt-1 text-[10px] uppercase tracking-[0.08em] text-[var(--mg-text-muted)]">{item.time}</p>
                </article>
              ))}
            </div>
            <button
              type="button"
              className="mt-6 w-full py-2.5 rounded-xl border border-[var(--mg-border-ghost)] text-[11px] font-semibold uppercase tracking-[0.12em] text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)] transition-colors"
            >
              View Full Audit Log
            </button>
          </aside>
        </div>
      </div>

      <section className="mg-card rounded-2xl p-5 lg:p-6">
        <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
          <h3 className="text-[20px] font-semibold text-[var(--mg-text-primary)] tracking-[-0.01em]">
            Portfolio Health Distribution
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
              <article key={item.name} className="rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
                <p className="text-[10px] uppercase tracking-[0.1em] text-[var(--mg-text-muted)] font-semibold">{item.name}</p>
                <div className="mt-3 flex items-end justify-between gap-2">
                  <p className="text-[30px] leading-none font-bold mg-kpi text-[var(--mg-text-primary)]">{item.value}</p>
                  <span className={`text-xs font-semibold ${isPositive ? "text-emerald-500" : "text-rose-500"}`}>{item.delta}</span>
                </div>
              </article>
            );
          })}
        </div>
      </section>
    </section>
  );
}
