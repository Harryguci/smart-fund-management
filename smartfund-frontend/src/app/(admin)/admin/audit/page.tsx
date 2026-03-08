import * as React from "react";
import { useAuditStream } from "@/features/admin-ops/queries/use-audit-stream";
import type { AuditEntityType } from "@/lib/api/admin/types";

export default function AdminAuditPage() {
  const [fromDate, setFromDate] = React.useState<string | undefined>();
  const [toDate, setToDate] = React.useState<string | undefined>();
  const [action, setAction] = React.useState<string | undefined>();
  const [entityType, setEntityType] = React.useState<string | undefined>();
  const [selectedEntryId, setSelectedEntryId] = React.useState<string | null>(null);

  const auditQuery = useAuditStream({
    fromDate,
    toDate,
    action,
    entityType: entityType as AuditEntityType | undefined,
  });

  return (
    <section className="space-y-3">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="text-2xl font-semibold">Audit Trail</h2>
          <p className="text-sm text-slate-600">
            Explore key operational and compliance actions for internal control and reporting.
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
          <label className="text-slate-600">
            Action
            <input
              type="text"
              placeholder="Contains…"
              className="ml-1 h-7 rounded-md border border-slate-300 px-2 text-xs"
              value={action ?? ""}
              onChange={(e) => setAction(e.target.value || undefined)}
            />
          </label>
          <label className="text-slate-600">
            Entity
            <select
              className="ml-1 h-7 rounded-md border border-slate-300 bg-white px-2 text-xs"
              value={entityType ?? ""}
              onChange={(e) => setEntityType(e.target.value || undefined)}
            >
              <option value="">All</option>
              <option value="fund">Fund</option>
              <option value="investor">Investor</option>
              <option value="transaction">Transaction</option>
              <option value="compliance">Compliance</option>
              <option value="system">System</option>
            </select>
          </label>
        </form>
      </div>
      <div className="overflow-hidden rounded-lg border bg-white shadow-sm">
        <div className="border-b bg-slate-50 px-4 py-2 text-xs font-medium text-slate-500">
          Audit stream
        </div>
        {auditQuery.isLoading && (
          <div className="px-4 py-6 text-sm text-slate-600">
            <div className="h-24 w-full animate-pulse rounded-md bg-slate-100" />
          </div>
        )}
        {auditQuery.error && (
          <div className="px-4 py-6 text-sm text-rose-600">
            Failed to load audit entries. Please adjust filters or try again.
          </div>
        )}
        {auditQuery.data && auditQuery.data.length === 0 && (
          <div className="px-4 py-6 text-sm text-slate-600">
            No audit entries matching the selected filters.
          </div>
        )}
        {auditQuery.data && auditQuery.data.length > 0 && (
          <div className="px-4 py-4 text-sm text-slate-700">
            <div className="overflow-x-auto">
              <table className="min-w-full border-separate border-spacing-y-1">
                <thead className="text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-3 py-2 text-left">Timestamp</th>
                    <th className="px-3 py-2 text-left">User</th>
                    <th className="px-3 py-2 text-left">Action</th>
                    <th className="px-3 py-2 text-left">Entity</th>
                    <th className="px-3 py-2 text-left">Result</th>
                  </tr>
                </thead>
                <tbody>
                  {auditQuery.data.map((entry) => (
                    <tr
                      key={entry.id}
                      className={`bg-white ${
                        entry.id === selectedEntryId ? "ring-1 ring-sky-200" : ""
                      } cursor-pointer`}
                      onClick={() => setSelectedEntryId(entry.id)}
                    >
                      <td className="px-3 py-2 align-middle text-xs">
                        {new Date(entry.timestamp).toLocaleString()}
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">
                        {entry.userName ?? entry.userId}
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">{entry.action}</td>
                      <td className="px-3 py-2 align-middle text-sm">
                        <div className="flex flex-col">
                          <span className="capitalize text-slate-900">{entry.entityType}</span>
                          <span className="text-xs text-slate-500">
                            {entry.entityDisplay ?? entry.entityId}
                          </span>
                        </div>
                      </td>
                      <td className="px-3 py-2 align-middle text-sm">
                        {entry.result ?? <span className="text-xs text-slate-400">n/a</span>}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
      {selectedEntryId && (
        <div className="overflow-hidden rounded-lg border bg-white shadow-sm">
          <div className="border-b bg-slate-50 px-4 py-2 text-xs font-medium text-slate-500">
            Entry details
          </div>
          <div className="px-4 py-4 text-sm text-slate-700">
            <p className="text-xs text-slate-600">
              Selected entry ID: <span className="font-mono text-slate-800">{selectedEntryId}</span>
            </p>
            <p className="mt-2 text-xs text-slate-500">
              (AI summary of related history can be added here once a dedicated endpoint is
              available.)
            </p>
          </div>
        </div>
      )}
    </section>
  );
}

