import * as React from "react";
import { useComplianceAction, useComplianceBreaches } from "@/features/compliance-lite/hooks";
import { useFundRagQuery } from "@/features/admin-ops/queries/use-fund-rag";
import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";

export default function AdminRiskPage() {
  const [status, setStatus] = React.useState<string | undefined>("open");
  const [severity, setSeverity] = React.useState<string | undefined>();
  const breachesQuery = useComplianceBreaches({
    status: status as any, // Type isn't easily exportable without looking at the file, sticking to a workaround for now or we will suppress it.
    severity: severity as any,
  });
  const actionMutation = useComplianceAction();

  const [selectedBreachId, setSelectedBreachId] = React.useState<string | null>(null);
  const [comment, setComment] = React.useState("");
  const selectedBreach = breachesQuery.data?.find((b) => b.id === selectedBreachId) ?? null;
  const ragMutation = useFundRagQuery(selectedBreach?.fundId);

  return (
    <section className="space-y-3">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="text-2xl font-semibold">Risk &amp; Compliance</h2>
          <p className="text-sm text-slate-600">
            Monitor current breaches, alerts, and manual approvals from ComplianceService.
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <label className="text-slate-600">
            Status
            <select
              className="ml-1 h-7 rounded-md border border-slate-300 bg-white px-2 text-xs"
              value={status ?? ""}
              onChange={(e) => setStatus(e.target.value || undefined)}
            >
              <option value="">All</option>
              <option value="open">Open</option>
              <option value="investigating">Investigating</option>
              <option value="approved">Approved</option>
              <option value="rejected">Rejected</option>
              <option value="closed">Closed</option>
            </select>
          </label>
          <label className="text-slate-600">
            Severity
            <select
              className="ml-1 h-7 rounded-md border border-slate-300 bg-white px-2 text-xs"
              value={severity ?? ""}
              onChange={(e) => setSeverity(e.target.value || undefined)}
            >
              <option value="">All</option>
              <option value="low">Low</option>
              <option value="medium">Medium</option>
              <option value="high">High</option>
              <option value="critical">Critical</option>
            </select>
          </label>
        </div>
      </div>
      <div className="overflow-hidden rounded-lg border bg-white shadow-sm">
        <div className="border-b bg-slate-50 px-4 py-2 text-xs font-medium text-slate-500">
          Breaches &amp; alerts
        </div>
        {breachesQuery.isLoading && (
          <div className="px-4 py-6 text-sm text-slate-600">
            <div className="h-24 w-full animate-pulse rounded-md bg-slate-100" />
          </div>
        )}
        {breachesQuery.error && (
          <div className="px-4 py-6 text-sm text-rose-600">
            Failed to load breaches. Please adjust filters or try again.
          </div>
        )}
        {breachesQuery.data && breachesQuery.data.length === 0 && (
          <div className="px-4 py-6 text-sm text-slate-600">
            No breaches matching the selected filters.
          </div>
        )}
        {breachesQuery.data && breachesQuery.data.length > 0 && (
          <div className="px-4 py-4 text-sm text-slate-700">
            <div className="overflow-x-auto">
              <table className="min-w-full border-separate border-spacing-y-1">
                <thead className="text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-3 py-2 text-left">Fund</th>
                    <th className="px-3 py-2 text-left">Rule</th>
                    <th className="px-3 py-2 text-left">Severity</th>
                    <th className="px-3 py-2 text-left">Status</th>
                    <th className="px-3 py-2 text-right">Metric</th>
                    <th className="px-3 py-2 text-right">Limit</th>
                    <th className="px-3 py-2 text-right">Opened</th>
                  </tr>
                </thead>
                <tbody>
                  {breachesQuery.data.map((breach) => (
                    <tr
                      key={breach.id}
                      className={`cursor-pointer bg-white ${
                        breach.id === selectedBreachId ? "ring-1 ring-sky-200" : ""
                      }`}
                      onClick={() => setSelectedBreachId(breach.id)}
                    >
                      <td className="px-3 py-2 align-middle text-sm">
                        <div className="flex flex-col">
                          <span className="font-medium text-slate-900">{breach.fundName}</span>
                          <span className="text-xs text-slate-500">{breach.fundId}</span>
                        </div>
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">
                        <div className="flex flex-col">
                          <span className="font-medium text-slate-900">{breach.ruleCode}</span>
                          <span className="text-xs text-slate-500">
                            {breach.ruleDescription.slice(0, 64)}
                            {breach.ruleDescription.length > 64 ? "…" : ""}
                          </span>
                        </div>
                      </td>
                      <td className="px-3 py-2 align-middle text-xs capitalize">
                        {breach.severity}
                      </td>
                      <td className="px-3 py-2 align-middle text-xs capitalize">
                        {breach.status}
                      </td>
                      <td className="px-3 py-2 align-middle text-right text-sm">
                        {breach.metricValue.toLocaleString()}
                        {breach.currency ? ` ${breach.currency}` : ""}
                      </td>
                      <td className="px-3 py-2 align-middle text-right text-sm">
                        {breach.limitValue.toLocaleString()}
                        {breach.currency ? ` ${breach.currency}` : ""}
                      </td>
                      <td className="px-3 py-2 align-middle text-right text-xs">
                        {new Date(breach.openedAt).toLocaleString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
      {selectedBreach && (
        <div className="overflow-hidden rounded-lg border bg-white shadow-sm">
          <div className="border-b bg-slate-50 px-4 py-2 text-xs font-medium text-slate-500">
            Breach details &amp; action
          </div>
          <div className="space-y-3 px-4 py-4 text-sm text-slate-700">
            <div>
              <p className="text-xs font-semibold text-slate-500">Rule</p>
              <p className="font-medium">
                {selectedBreach.ruleCode} – {selectedBreach.ruleDescription}
              </p>
            </div>
            <div className="grid gap-3 md:grid-cols-3">
              <div>
                <p className="text-xs font-semibold text-slate-500">Metric</p>
                <p>
                  {selectedBreach.metricValue.toLocaleString()} {selectedBreach.currency ?? ""}
                </p>
              </div>
              <div>
                <p className="text-xs font-semibold text-slate-500">Limit</p>
                <p>
                  {selectedBreach.limitValue.toLocaleString()} {selectedBreach.currency ?? ""}
                </p>
              </div>
              <div>
                <p className="text-xs font-semibold text-slate-500">Status</p>
                <p className="capitalize">{selectedBreach.status}</p>
              </div>
            </div>
            <form
              className="space-y-2"
              onSubmit={(event) => {
                event.preventDefault();
              }}
            >
              <label className="block text-xs font-semibold text-slate-500">
                Comment
                <textarea
                  className="mt-1 w-full rounded-md border border-slate-300 px-2 py-1 text-sm"
                  rows={3}
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                  placeholder="Mandatory comment for approval, rejection, or investigation."
                />
              </label>
              <div className="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  className="inline-flex items-center rounded-md bg-emerald-600 px-3 py-1 text-xs font-medium text-white hover:bg-emerald-500"
                  disabled={actionMutation.isPending || !comment.trim()}
                  onClick={() =>
                    actionMutation.mutate({
                      breachId: selectedBreach.id,
                      payload: { action: "approve", comment },
                    })
                  }
                >
                  Approve
                </button>
                <button
                  type="button"
                  className="inline-flex items-center rounded-md bg-rose-600 px-3 py-1 text-xs font-medium text-white hover:bg-rose-500"
                  disabled={actionMutation.isPending || !comment.trim()}
                  onClick={() =>
                    actionMutation.mutate({
                      breachId: selectedBreach.id,
                      payload: { action: "reject", comment },
                    })
                  }
                >
                  Reject
                </button>
                <button
                  type="button"
                  className="inline-flex items-center rounded-md bg-amber-500 px-3 py-1 text-xs font-medium text-white hover:bg-amber-400"
                  disabled={actionMutation.isPending || !comment.trim()}
                  onClick={() =>
                    actionMutation.mutate({
                      breachId: selectedBreach.id,
                      payload: { action: "investigating", comment },
                    })
                  }
                >
                  Mark as investigating
                </button>
                {actionMutation.isError && (
                  <span className="text-xs text-rose-600">Failed to submit action.</span>
                )}
                {actionMutation.isSuccess && (
                  <span className="text-xs text-emerald-600">Action submitted.</span>
                )}
              </div>
            </form>
            <div className="space-y-2 border-t border-slate-100 pt-3">
              <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                Fund sentiment context
              </p>
              <MarketSentimentPulse tickers={[selectedBreach.fundId]} />
            </div>
            <div className="space-y-2 border-t border-slate-100 pt-3">
              <div className="flex items-center justify-between gap-2">
                <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                  AI-assisted explanation
                </p>
                <button
                  type="button"
                  className="inline-flex items-center rounded-md bg-slate-900 px-3 py-1 text-xs font-medium text-white hover:bg-slate-800 disabled:opacity-60"
                  disabled={ragMutation.isPending}
                  onClick={() => {
                    if (!selectedBreach) return;
                    const q = `Explain why exceeding rule ${selectedBreach.ruleCode} for fund ${selectedBreach.fundName} (metric ${selectedBreach.metricValue} vs limit ${selectedBreach.limitValue}) is a risk.`;
                    ragMutation.mutate(q);
                  }}
                >
                  {ragMutation.isPending ? "Explaining…" : "Explain this breach"}
                </button>
              </div>
              {ragMutation.isError && (
                <p className="text-xs text-rose-600">
                  Failed to load AI explanation. Please try again later.
                </p>
              )}
              {ragMutation.data && (
                <div className="space-y-1 rounded-md bg-slate-50 p-3 text-xs text-slate-700">
                  <p className="font-semibold text-slate-900">Summary</p>
                  <p>{ragMutation.data.answer}</p>
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </section>
  );
}

