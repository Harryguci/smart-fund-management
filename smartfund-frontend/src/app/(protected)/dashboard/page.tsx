import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { InvestorMarketBoard } from "@/features/investor/components/investor-market-board";
import { ThemeToggle } from "@/components/theme-toggle";
import { MarketBenchmarksBar } from "@/features/investor/components/market-benchmarks-bar";
import { PortfolioKpiCards } from "@/features/investor/components/portfolio-kpi-cards";
import { FundAllocationChart } from "@/features/investor/components/fund-allocation-chart";
import { FundPositionsTable } from "@/features/investor/components/fund-positions-table";
import { InvestorAiOutlookCard } from "@/features/investor/components/investor-ai-outlook-card";
import { InvestorRagFab } from "@/features/investor/components/investor-rag-fab";
import { RecentTransactions } from "@/features/investor/components/recent-transactions";

export default async function DashboardPage() {
  const t = await getTranslations("Dashboard");

  return (
    <section className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between gap-4 flex-wrap">
        <div className="flex flex-col gap-1">
          <h2 className="text-2xl font-bold text-[var(--mg-text-primary)] tracking-tight">{t("title")}</h2>
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
        </div>
        <div className="flex items-center gap-3 flex-wrap">
          <ThemeToggle />
          <Link
            href="/sentiment"
            className="mg-btn-secondary py-2 px-5 text-xs flex items-center gap-2"
          >
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M21 12V3H12" />
              <path d="M21 3 13.5 10.5" />
              <path d="M10.5 13.5 3 21" />
            </svg>
            {t("marketSentiment")}
          </Link>
          <Link
            href="/balances"
            className="mg-btn-primary py-2 px-5 text-xs flex items-center gap-2"
          >
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <circle cx="12" cy="12" r="10" /><line x1="12" y1="8" x2="12" y2="16" /><line x1="8" y1="12" x2="16" y2="12" />
            </svg>
            {t("subscribe")}
          </Link>
        </div>
      </div>

      {/* Market benchmarks bar */}
      <MarketBenchmarksBar />

      {/* KPI summary cards */}
      <PortfolioKpiCards />

      {/* Fund allocation chart + recent transactions */}
      <div className="grid grid-cols-1 lg:grid-cols-5 gap-6">
        <div className="lg:col-span-2">
          <FundAllocationChart />
        </div>
        <div className="lg:col-span-2">
          <RecentTransactions limit={8} />
        </div>
        <div className="lg:col-span-1">
          <InvestorAiOutlookCard />
        </div>
      </div>

      {/* Fund holdings table */}
      <FundPositionsTable />

      {/* Live market board */}
      <InvestorMarketBoard />

      <InvestorRagFab />
    </section>
  );
}
