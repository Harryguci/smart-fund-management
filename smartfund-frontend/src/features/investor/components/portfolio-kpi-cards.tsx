"use client";

import { useInvestorWalletSummary, useInvestorCertificatePositionsAllFunds } from "@/features/investor/queries/use-investor-balances";

function SkeletonCard() {
  return (
    <div className="mg-card p-5 flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <div className="h-3 w-28 rounded bg-[var(--mg-border)] animate-pulse" />
        <div className="h-8 w-8 rounded-lg bg-[var(--mg-border)] animate-pulse" />
      </div>
      <div className="h-7 w-36 rounded bg-[var(--mg-border)] animate-pulse" />
      <div className="h-3 w-24 rounded bg-[var(--mg-border)] animate-pulse" />
    </div>
  );
}

interface KpiCardProps {
  label: string;
  value: string;
  meta: string;
  icon: React.ReactNode;
  accentColor: string;
}

function KpiCard({ label, value, meta, icon, accentColor }: KpiCardProps) {
  return (
    <div className="mg-card p-5 flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <span className="text-[11px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">{label}</span>
        <div
          className="h-8 w-8 rounded-lg flex items-center justify-center shrink-0"
          style={{ background: `${accentColor}18` }}
        >
          <span style={{ color: accentColor }}>{icon}</span>
        </div>
      </div>
      <p className="text-2xl font-bold mg-data text-[var(--mg-text-primary)] leading-none">{value}</p>
      <p className="text-xs text-[var(--mg-text-muted)]">{meta}</p>
    </div>
  );
}

export function PortfolioKpiCards() {
  const walletQuery = useInvestorWalletSummary();
  const positionsQuery = useInvestorCertificatePositionsAllFunds();

  const isLoading = walletQuery.isLoading || positionsQuery.isLoading;

  if (isLoading) {
    return (
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        {[0, 1, 2, 3].map((i) => <SkeletonCard key={i} />)}
      </div>
    );
  }

  const wallet = walletQuery.data;
  const positions = positionsQuery.data ?? [];

  const primaryCurrency = wallet?.balances?.[0]?.currency ?? "VND";
  const totalBalance = wallet?.totalBalance ?? 0;
  const totalUnits = positions.reduce((sum, p) => sum + p.unitsBalance, 0);
  const activeCount = positions.filter((p) => p.unitsBalance > 0).length;

  const fmt = (n: number) =>
    n >= 1_000_000_000
      ? `${(n / 1_000_000_000).toFixed(2)}B`
      : n >= 1_000_000
      ? `${(n / 1_000_000).toFixed(2)}M`
      : n.toLocaleString(undefined, { maximumFractionDigits: 2 });

  const cards: KpiCardProps[] = [
    {
      label: "Total Portfolio Value",
      value: `${fmt(totalBalance)} ${primaryCurrency}`,
      meta: "Wallet balance",
      accentColor: "var(--mg-accent-start)",
      icon: (
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <path d="M20 12V22H4V12" /><path d="M22 7H2v5h20V7z" /><path d="M12 22V7" /><path d="M12 7H7.5a2.5 2.5 0 0 1 0-5C11 2 12 7 12 7z" /><path d="M12 7h4.5a2.5 2.5 0 0 0 0-5C13 2 12 7 12 7z" />
        </svg>
      ),
    },
    {
      label: "Total Units",
      value: totalUnits.toLocaleString(undefined, { maximumFractionDigits: 4 }),
      meta: `Across ${activeCount} fund${activeCount !== 1 ? "s" : ""}`,
      accentColor: "var(--mg-success)",
      icon: (
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <line x1="18" y1="20" x2="18" y2="10" /><line x1="12" y1="20" x2="12" y2="4" /><line x1="6" y1="20" x2="6" y2="14" />
        </svg>
      ),
    },
    {
      label: "Active Positions",
      value: activeCount.toString(),
      meta: `${activeCount} fund position${activeCount !== 1 ? "s" : ""}`,
      accentColor: "var(--mg-warning)",
      icon: (
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <polyline points="22 12 18 12 15 21 9 3 6 12 2 12" />
        </svg>
      ),
    },
    {
      label: "Cash Balance",
      value: `${fmt(totalBalance)} ${primaryCurrency}`,
      meta: "Available in wallet",
      accentColor: "var(--mg-info)",
      icon: (
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <rect x="2" y="5" width="20" height="14" rx="2" /><line x1="2" y1="10" x2="22" y2="10" />
        </svg>
      ),
    },
  ];

  return (
    <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
      {cards.map((card) => (
        <KpiCard key={card.label} {...card} />
      ))}
    </div>
  );
}
