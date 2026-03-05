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
    <section className="space-y-3">
      <div>
        <h2 className="text-2xl font-semibold">Funds</h2>
        <p className="text-sm text-slate-600">
          Overview of funds with key NAV, AUM, cash metrics, and AI-assisted document insights.
        </p>
      </div>
      <div className="overflow-hidden rounded-lg border bg-white shadow-sm">
        <div className="border-b bg-slate-50 px-4 py-2 text-xs font-medium text-slate-500">
          Funds
        </div>
        {fundsQuery.isLoading && (
          <div className="px-4 py-6 text-sm text-slate-600">
            <div className="h-24 w-full animate-pulse rounded-md bg-slate-100" />
          </div>
        )}
        {fundsQuery.error && (
          <div className="px-4 py-6 text-sm text-rose-600">
            Failed to load funds. Please try again.
          </div>
        )}
        {fundsQuery.data && fundsQuery.data.length === 0 && (
          <div className="px-4 py-6 text-sm text-slate-600">No funds configured yet.</div>
        )}
        {fundsQuery.data && fundsQuery.data.length > 0 && (
          <div className="px-4 py-4 text-sm text-slate-700">
            <div className="overflow-x-auto">
              <table className="min-w-full border-separate border-spacing-y-1">
                <thead className="text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-3 py-2 text-left">Fund</th>
                    <th className="px-3 py-2 text-right">NAV</th>
                    <th className="px-3 py-2 text-right">AUM</th>
                    <th className="px-3 py-2 text-right">Cash %</th>
                    <th className="px-3 py-2 text-right">Investors</th>
                    <th className="px-3 py-2 text-right">Status</th>
                  </tr>
                </thead>
                <tbody>
                  {fundsQuery.data.map((fund) => (
                    <tr
                      key={fund.fundId}
                      className={`bg-white ${
                        selectedFundId === fund.fundId ? "ring-1 ring-sky-200" : ""
                      } cursor-pointer`}
                      onClick={() => setSelectedFundId(fund.fundId)}
                    >
                      <td className="px-3 py-2 align-middle">
                        <div className="flex flex-col">
                          <span className="text-sm font-medium text-slate-900">{fund.name}</span>
                          <span className="text-xs text-slate-500">
                            {fund.currency} • {fund.fundId}
                          </span>
                        </div>
                      </td>
                      <td className="px-3 py-2 text-right align-middle">
                        <div className="flex flex-col items-end">
                          <span className="text-sm font-medium">
                            {fund.nav.toLocaleString(undefined, {
                              minimumFractionDigits: 2,
                              maximumFractionDigits: 4,
                            })}
                          </span>
                          <span className="text-xs text-slate-500">
                            as of {new Date(fund.navDate).toLocaleDateString()}
                          </span>
                        </div>
                      </td>
                      <td className="px-3 py-2 text-right align-middle">
                        <span className="text-sm font-medium">
                          {fund.aum.toLocaleString(undefined, {
                            style: "currency",
                            currency: fund.currency,
                            maximumFractionDigits: 0,
                          })}
                        </span>
                      </td>
                      <td className="px-3 py-2 text-right align-middle">
                        {fund.cashPercentage != null ? (
                          <span className="text-sm font-medium">
                            {fund.cashPercentage.toFixed(1)}%
                          </span>
                        ) : (
                          <span className="text-xs text-slate-400">n/a</span>
                        )}
                      </td>
                      <td className="px-3 py-2 text-right align-middle">
                        <span className="text-sm font-medium">{fund.investorCount ?? 0}</span>
                      </td>
                      <td className="px-3 py-2 text-right align-middle">
                        <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-700">
                          {fund.status}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
      {selectedFund && (
        <div className="grid gap-3 lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
          <FundRagPanel fundId={selectedFund.fundId} fundName={selectedFund.name} />
          <div className="space-y-3">
            <MarketPricePulse symbols={["AAPL"]} />
            <MarketSentimentPulse tickers={[selectedFund.fundId]} />
          </div>
        </div>
      )}
    </section>
  );
}

