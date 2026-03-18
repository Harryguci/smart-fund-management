"use client";

import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";
import { AiLabel } from "@/features/admin-ops/components/ai-label";
import { FlowsForecastChart } from "@/features/admin-ops/components/flows-forecast-chart";
import { useFundsSummary, useNetFlowsOverview } from "@/features/admin-ops/queries/use-funds-summary";
import { useFlowsForecast } from "@/features/admin-ops/queries/use-flows-forecast";
import { MarketPricePulse } from "@/features/market-data/components/market-price-pulse";
import { StockBoard } from "@/features/market-data/components/stock-board";

export default function AdminDashboardPage() {
  const netFlowsQuery = useNetFlowsOverview();
  const fundsQuery = useFundsSummary();

  const firstFund = fundsQuery.data?.[0];
  const forecastQuery = useFlowsForecast({
    fundId: firstFund?.fundId,
    horizonDays: 30,
  });

  return (
    <section className="space-y-6">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">Admin Dashboard</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          Operations and risk overview for finance specialists, with AI-assisted insights.
        </p>
      </div>

      <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
        {/* Net Flows */}
        <div className="mg-card">
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-3">Net flows</p>
          {netFlowsQuery.isLoading && (
            <div className="mt-3 h-10 w-full animate-pulse rounded-md bg-white/5" />
          )}
          {netFlowsQuery.error && (
            <p className="mt-2 text-xs text-rose-400">
              Failed to load net flows overview.
            </p>
          )}
          {netFlowsQuery.data && (
            <div className="space-y-3 mt-1">
              <div className="flex justify-between items-end">
                <span className="text-xs text-[var(--mg-text-secondary)]">Today</span>
                <span className="text-lg font-bold text-white mg-data leading-none">
                  {netFlowsQuery.data.todayNetFlow.toLocaleString()}
                </span>
              </div>
              <div className="flex justify-between items-end">
                <span className="text-xs text-[var(--mg-text-secondary)]">Last 7 days</span>
                <span className="text-lg font-bold text-[var(--mg-accent-start)] mg-data leading-none drop-shadow-[0_0_8px_var(--mg-accent-glow)]">
                  {netFlowsQuery.data.last7DaysNetFlow.toLocaleString()}
                </span>
              </div>
            </div>
          )}
        </div>

        {/* NAV & AUM */}
        <div className="mg-card">
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-3">NAV & AUM</p>
          {fundsQuery.isLoading && (
            <div className="mt-3 h-10 w-full animate-pulse rounded-md bg-white/5" />
          )}
          {fundsQuery.error && (
            <p className="mt-2 text-xs text-rose-400">Failed to load funds snapshot.</p>
          )}
          {firstFund && (
            <div className="space-y-3 mt-1">
              <p className="font-bold text-white text-base">{firstFund.name}</p>
              <div className="flex justify-between items-end">
                <span className="text-xs text-[var(--mg-text-secondary)]">NAV</span>
                <span className="font-bold text-white mg-data">
                  {firstFund.nav.toLocaleString(undefined, {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 4,
                  })}{" "}
                  <span className="text-[10px] text-[var(--mg-text-muted)] font-normal">{firstFund.currency}</span>
                </span>
              </div>
              <div className="flex justify-between items-end">
                <span className="text-xs text-[var(--mg-text-secondary)]">AUM</span>
                <span className="font-bold text-[var(--mg-success)] mg-data drop-shadow-[0_0_8px_rgba(38,229,165,0.4)]">
                  {firstFund.aum.toLocaleString(undefined, {
                    style: "currency",
                    currency: firstFund.currency,
                    maximumFractionDigits: 0,
                  })}
                </span>
              </div>
            </div>
          )}
          {!fundsQuery.isLoading && !fundsQuery.error && !firstFund && (
            <p className="mt-2 text-xs text-[var(--mg-text-muted)]">No funds available yet.</p>
          )}
        </div>

        {/* Forecast */}
        <div className="mg-card">
          <div className="flex items-center justify-between mb-3">
            <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider">Forecast (30d)</p>
            <AiLabel />
          </div>
          {!firstFund && (
            <p className="mt-2 text-xs text-[var(--mg-text-muted)]">
              Add a fund to see a forecast.
            </p>
          )}
          {firstFund && forecastQuery.isLoading && (
            <div className="mt-3 h-32 w-full animate-pulse rounded-md bg-white/5" />
          )}
          {firstFund && forecastQuery.error && (
            <p className="mt-2 text-xs text-rose-400">
              AI service unavailable.
            </p>
          )}
          {firstFund && forecastQuery.data && (
            <div>
              <p className="mb-3 text-xs font-medium text-[var(--mg-text-secondary)]">{firstFund.name}</p>
              <div className="bg-black/20 rounded-xl p-2">
                <FlowsForecastChart data={forecastQuery.data} height={140} />
              </div>
            </div>
          )}
        </div>

        {/* Pending Items */}
        <div className="mg-card">
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-3">Pending items</p>
          <div className="space-y-3">
            <p className="text-sm text-[var(--mg-text-secondary)] leading-relaxed">
              Lists pending manual approvals and compliance checks from ComplianceService.
            </p>
            <div className="flex gap-2">
              <span className="mg-badge mg-badge-accent">2 Alerts</span>
              <span className="mg-badge mg-badge-success">All Clear</span>
            </div>
          </div>
        </div>

        <MarketPricePulse symbols={["AAPL"]} />
        <MarketSentimentPulse tickers={["AAPL"]} />

        <div className="lg:col-span-3">
          <StockBoard initialSymbols={["AAPL", "MSFT", "SPY"]} />
        </div>
      </div>
    </section>
  );
}
