import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";
import { useFundsSummary, useNetFlowsOverview } from "@/features/admin-ops/queries/use-funds-summary";

export default function AdminDashboardPage() {
  const netFlowsQuery = useNetFlowsOverview();
  const fundsQuery = useFundsSummary();

  const firstFund = fundsQuery.data?.[0];

  return (
    <section className="space-y-4">
      <div>
        <h2 className="text-2xl font-semibold">Admin Dashboard</h2>
        <p className="text-sm text-slate-600">
          Operations and risk overview for finance specialists.
        </p>
      </div>
      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
        <div className="rounded-lg border bg-white p-4 shadow-sm">
          <p className="text-xs font-medium text-slate-500">Net flows</p>
          {netFlowsQuery.isLoading && (
            <div className="mt-3 h-10 w-full animate-pulse rounded-md bg-slate-100" />
          )}
          {netFlowsQuery.error && (
            <p className="mt-2 text-xs text-rose-600">
              Failed to load net flows overview. Please try again.
            </p>
          )}
          {netFlowsQuery.data && (
            <div className="mt-2 space-y-1 text-sm text-slate-700">
              <p>
                Today net flow:{" "}
                <span className="font-semibold">
                  {netFlowsQuery.data.todayNetFlow.toLocaleString()}
                </span>
              </p>
              <p>
                Last 7 days net flow:{" "}
                <span className="font-semibold">
                  {netFlowsQuery.data.last7DaysNetFlow.toLocaleString()}
                </span>
              </p>
            </div>
          )}
        </div>
        <div className="rounded-lg border bg-white p-4 shadow-sm">
          <p className="text-xs font-medium text-slate-500">NAV &amp; AUM</p>
          {fundsQuery.isLoading && (
            <div className="mt-3 h-10 w-full animate-pulse rounded-md bg-slate-100" />
          )}
          {fundsQuery.error && (
            <p className="mt-2 text-xs text-rose-600">Failed to load funds snapshot.</p>
          )}
          {firstFund && (
            <div className="mt-2 space-y-1 text-sm text-slate-700">
              <p className="font-semibold text-slate-900">{firstFund.name}</p>
              <p>
                NAV:{" "}
                <span className="font-semibold">
                  {firstFund.nav.toLocaleString(undefined, {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 4,
                  })}{" "}
                  {firstFund.currency}
                </span>
              </p>
              <p>
                AUM:{" "}
                <span className="font-semibold">
                  {firstFund.aum.toLocaleString(undefined, {
                    style: "currency",
                    currency: firstFund.currency,
                    maximumFractionDigits: 0,
                  })}
                </span>
              </p>
            </div>
          )}
          {!fundsQuery.isLoading && !fundsQuery.error && !firstFund && (
            <p className="mt-2 text-xs text-slate-600">No funds available yet.</p>
          )}
        </div>
        <div className="rounded-lg border bg-white p-4 shadow-sm">
          <p className="text-xs font-medium text-slate-500">Pending items</p>
          <p className="mt-2 text-sm text-slate-600">
            Lists pending manual approvals and compliance checks from ComplianceService, plus any
            high-risk alerts requiring action.
          </p>
        </div>
        <MarketSentimentPulse tickers={["AAPL"]} />
      </div>
    </section>
  );
}

