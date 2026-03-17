"use client";

import * as React from "react";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { FundRagPanel } from "@/features/admin-ops/components/fund-rag-panel";
import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";
import { MarketPricePulse } from "@/features/market-data/components/market-price-pulse";

export default function AdminFundsPage() {
  const fundsQuery = useFundsSummary();
  const [selectedFundId, setSelectedFundId] = React.useState<string | null>(null);

  const selectedFund =
    fundsQuery.data?.find((fund) => fund.fundId === selectedFundId) ?? null;

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">Investment Funds</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          Real-time NAV, AUM, and liquidity metrics with AI-assisted document exploration.
        </p>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        <div className="bg-white/[0.02] px-6 py-3 border-b border-white/5 flex items-center justify-between">
          <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">Active Portfolios</span>
          <span className="mg-badge mg-badge-accent font-bold">{fundsQuery.data?.length ?? 0} Funds</span>
        </div>

        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-white/5">
            <thead className="bg-white/[0.01]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">Fund Details</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">NAV</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">AUM</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">Liquidity</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">Investors</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-white/5 bg-transparent">
              {fundsQuery.isLoading && (
                <tr>
                  <td colSpan={6} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
                      <span className="text-sm text-[var(--mg-text-muted)] font-medium">Loading funds...</span>
                    </div>
                  </td>
                </tr>
              )}
              {fundsQuery.error && (
                <tr>
                  <td colSpan={6} className="px-6 py-20 text-center text-sm text-rose-400 font-medium">
                    Failed to load funds inventory.
                  </td>
                </tr>
              )}
              {fundsQuery.data?.length === 0 && (
                <tr>
                  <td colSpan={6} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium">
                    No investment funds found.
                  </td>
                </tr>
              )}
              {fundsQuery.data?.map((fund) => {
                const isSelected = selectedFundId === fund.fundId;
                return (
                  <tr
                    key={fund.fundId}
                    className={`transition-all duration-200 cursor-pointer group ${
                      isSelected ? "bg-[var(--mg-accent-start)]/10" : "hover:bg-white/[0.03]"
                    }`}
                    onClick={() => setSelectedFundId(fund.fundId)}
                  >
                    <td className="px-6 py-5 align-middle relative">
                      {isSelected && (
                        <div className="absolute left-0 top-1.5 bottom-1.5 w-1 bg-[var(--mg-accent-start)] rounded-r-sm shadow-[0_0_8px_var(--mg-accent-glow)]" />
                      )}
                      <div className="flex flex-col">
                        <span className={`text-sm font-bold transition-colors ${isSelected ? 'text-[var(--mg-accent-start)]' : 'text-white group-hover:text-[var(--mg-accent-start)]'}`}>
                          {fund.name}
                        </span>
                        <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                          {fund.currency} • {fund.fundId}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <div className="flex flex-col items-end">
                        <span className="text-sm font-bold text-white mg-data drop-shadow-[0_0_4px_rgba(255,255,255,0.1)]">
                          {fund.nav.toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 4,
                          })}
                        </span>
                        <span className="text-[10px] font-semibold text-[var(--mg-text-muted)] uppercase mt-0.5">
                          {new Date(fund.navDate).toLocaleDateString()}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <span className="text-sm font-bold text-[var(--mg-success)] mg-data drop-shadow-[0_0_8px_rgba(38,229,165,0.3)]">
                        {fund.aum.toLocaleString(undefined, {
                          style: "currency",
                          currency: fund.currency,
                          maximumFractionDigits: 0,
                        })}
                      </span>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      {fund.cashPercentage != null ? (
                        <span className="text-sm font-bold text-white mg-data opacity-90">
                          {fund.cashPercentage.toFixed(1)}%
                        </span>
                      ) : (
                        <span className="text-xs text-[var(--mg-text-muted)]">N/A</span>
                      )}
                    </td>
                    <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                      {fund.investorCount ?? 0}
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <span
                        className={`mg-badge ${
                          fund.status === "active" ? "mg-badge-success" : "mg-badge-accent"
                        }`}
                      >
                        {fund.status}
                      </span>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      {selectedFund && (
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_400px]">
          <FundRagPanel fundId={selectedFund.fundId} fundName={selectedFund.name} />
          <div className="space-y-6">
            <MarketPricePulse symbols={["AAPL"]} />
            <MarketSentimentPulse tickers={[selectedFund.fundId]} />
          </div>
        </div>
      )}
    </section>
  );
}
