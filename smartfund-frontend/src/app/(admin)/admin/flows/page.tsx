import * as React from "react";
import { useFundFlows } from "@/features/admin-ops/queries/use-fund-flows";

export default function AdminFlowsPage() {
  const [fromDate, setFromDate] = React.useState<string | undefined>();
  const [toDate, setToDate] = React.useState<string | undefined>();
  const flowsQuery = useFundFlows({ fromDate, toDate });

  return (
    <section className="space-y-3">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="text-2xl font-semibold">Subscriptions &amp; Redemptions</h2>
          <p className="text-sm text-slate-600">
            Monitor net flows, large tickets, and fund-level cash movements.
          </p>
        </div>
        <form
          className="flex flex-wrap items-center gap-2 text-xs"
          onSubmit={(event) => event.preventDefault()}
        >
          <label className="text-slate-600">
            From
            <input
              type="date"
              className="ml-1 h-7 rounded-md border border-slate-300 px-2 text-xs"
              value={fromDate ?? ""}
              onChange={(e) => setFromDate(e.target.value || undefined)}
            />
          </label>
          <label className="text-slate-600">
            To
            <input
              type="date"
              className="ml-1 h-7 rounded-md border border-slate-300 px-2 text-xs"
              value={toDate ?? ""}
              onChange={(e) => setToDate(e.target.value || undefined)}
            />
          </label>
        </form>
      </div>
      <div className="overflow-hidden rounded-lg border bg-white shadow-sm">
        <div className="border-b bg-slate-50 px-4 py-2 text-xs font-medium text-slate-500">
          Flows
        </div>
        {flowsQuery.isLoading && (
          <div className="px-4 py-6 text-sm text-slate-600">
            <div className="h-24 w-full animate-pulse rounded-md bg-slate-100" />
          </div>
        )}
        {flowsQuery.error && (
          <div className="px-4 py-6 text-sm text-rose-600">
            Failed to load flows. Please adjust filters or try again.
          </div>
        )}
        {flowsQuery.data && flowsQuery.data.length === 0 && (
          <div className="px-4 py-6 text-sm text-slate-600">No flows for the selected period.</div>
        )}
        {flowsQuery.data && flowsQuery.data.length > 0 && (
          <div className="px-4 py-4 text-sm text-slate-700">
            <div className="overflow-x-auto">
              <table className="min-w-full border-separate border-spacing-y-1">
                <thead className="text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-3 py-2 text-left">Date</th>
                    <th className="px-3 py-2 text-left">Fund</th>
                    <th className="px-3 py-2 text-left">Type</th>
                    <th className="px-3 py-2 text-right">Amount</th>
                    <th className="px-3 py-2 text-left">Investor</th>
                    <th className="px-3 py-2 text-left">Channel</th>
                  </tr>
                </thead>
                <tbody>
                  {flowsQuery.data.map((flow) => (
                    <tr key={flow.id} className="bg-white">
                      <td className="px-3 py-2 align-middle text-sm">
                        {new Date(flow.createdAt).toLocaleString()}
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">
                        <div className="flex flex-col">
                          <span className="font-medium text-slate-900">{flow.fundName}</span>
                          <span className="text-xs text-slate-500">{flow.fundId}</span>
                        </div>
                      </td>
                      <td className="px-3 py-2 align-middle text-sm capitalize">
                        {flow.type}
                      </td>
                      <td className="px-3 py-2 align-middle text-right text-sm font-medium">
                        {flow.amount.toLocaleString(undefined, {
                          style: "currency",
                          currency: flow.currency,
                          maximumFractionDigits: 0,
                        })}
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">
                        {flow.investorName ?? <span className="text-xs text-slate-400">n/a</span>}
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">
                        {flow.channel ?? <span className="text-xs text-slate-400">n/a</span>}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </section>
  );
}

