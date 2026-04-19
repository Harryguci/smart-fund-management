"use client";

import { useMemo, useState } from "react";
import {
  useAdminCertificateMovements,
  useAdminCertificatePosition,
  useAdminCertificateRequests,
  useApproveAdminCertificateRequest,
  useCertificateLedgerReconciliation,
  useCreateAdminCertificateRequest,
  useExecuteAdminCertificateRequest,
  useFundCertificateCapTable,
  useRejectAdminCertificateRequest,
} from "@/features/admin-ops/queries/use-fund-certificates";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useAdminInvestors } from "@/features/admin/queries/use-admin-investors";
import { ApiError, mapApiError } from "@/lib/api/errors";
import type { AdminCertificateRequestStatus, FundCapTableResponse } from "@/lib/api/admin/certificates";

const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function downloadCapTableCsv(data: FundCapTableResponse) {
  const lines = [
    "investorId,unitsBalance,totalFundUnitsOutstanding,ownershipPercentage,updatedAtUtc",
    ...data.items.map(
      (r) =>
        `${r.investorId},${r.unitsBalance},${r.totalFundUnitsOutstanding},${r.ownershipPercentage},${r.updatedAtUtc}`
    ),
  ];
  const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = `cap-table-${data.fundId}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}

function toPositiveNumber(value: string): number {
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : 0;
}

function getCertificatesErrorMessage(error: unknown): string {
  console.error('Certificate error:', error);
  if (error instanceof ApiError) {
    if (error.status === 404) {
      return "Certificate API route is unavailable. Please verify FundBalanceService and API Gateway are running latest routes.";
    }
    if (error.status === 403) {
      return "You do not have permission to access specialist certificate resources.";
    }
    return mapApiError(error.status, error.code);
  }
  return "An unexpected error occurred while loading certificate data.";
}

export default function AdminFundCertificatesPage() {
  const [investorId, setInvestorId] = useState("");
  const [fundId, setFundId] = useState("");
  const [type, setType] = useState<"Issuance" | "Redemption">("Issuance");
  const [units, setUnits] = useState("10");
  const [amount, setAmount] = useState("1000000");
  const [note, setNote] = useState("");
  const [createReferenceId, setCreateReferenceId] = useState("");
  const [statusFilter, setStatusFilter] = useState<AdminCertificateRequestStatus | "">("");
  const [selectedInvestorId, setSelectedInvestorId] = useState("");
  const [selectedRequestId, setSelectedRequestId] = useState<string | null>(null);
  const [decisionNotesByRequest, setDecisionNotesByRequest] = useState<Record<string, string>>({});
  const [currentActionRequestId, setCurrentActionRequestId] = useState<string | null>(null);
  const [formTouched, setFormTouched] = useState(false);
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);

  const fundsSummaryQuery = useFundsSummary();
  const availableFunds = fundsSummaryQuery.data ?? [];
  const effectiveFundId = fundId.trim() || availableFunds[0]?.fundId || "default-fund";

  const requestFilters = useMemo(
    () => ({
      status: statusFilter || undefined,
      investorId: selectedInvestorId || undefined,
      fundId: effectiveFundId || undefined,
      page: 1,
      pageSize: 50,
    }),
    [statusFilter, selectedInvestorId, effectiveFundId]
  );

  const requestsQuery = useAdminCertificateRequests(requestFilters);
  const investorsQuery = useAdminInvestors({ skipCount: 0, maxResultCount: 200, sorting: "fullName ASC" });
  const positionQuery = useAdminCertificatePosition(selectedInvestorId || undefined, effectiveFundId);
  const movementsQuery = useAdminCertificateMovements(selectedInvestorId || undefined, effectiveFundId, 1, 20);
  const capTableQuery = useFundCertificateCapTable(effectiveFundId, 1, 200);
  const ledgerReconciliationQuery = useCertificateLedgerReconciliation(undefined);

  const createMutation = useCreateAdminCertificateRequest();
  const approveMutation = useApproveAdminCertificateRequest();
  const rejectMutation = useRejectAdminCertificateRequest();
  const executeMutation = useExecuteAdminCertificateRequest();
  const selectedInvestor = (investorsQuery.data?.items ?? []).find(
    (investor) => String(investor.id).trim() === investorId.trim()
  );
  const resolvedInvestorGuid =
    (selectedInvestor?.id && GUID_REGEX.test(selectedInvestor.id) ? selectedInvestor.id : null) ??
    (selectedInvestor?.userId && GUID_REGEX.test(selectedInvestor.userId) ? selectedInvestor.userId : null);
  const createUnits = toPositiveNumber(units);
  const createAmount = toPositiveNumber(amount);
  const isInvestorIdValid = investorId.trim().length > 0;
  const isFundIdValid = effectiveFundId.trim().length > 0;
  const isCreateFormValid = isInvestorIdValid && isFundIdValid && createUnits > 0 && createAmount > 0;

  const stats = useMemo(() => {
    const requests = requestsQuery.data ?? [];
    return {
      total: requests.length,
      submitted: requests.filter((x) => x.status === "Submitted").length,
      approved: requests.filter((x) => x.status === "Approved").length,
      rejected: requests.filter((x) => x.status === "Rejected").length,
      executed: requests.filter((x) => x.status === "Executed").length,
    };
  }, [requestsQuery.data]);

  const selectedRequest = (requestsQuery.data ?? []).find((r) => r.requestId === selectedRequestId) ?? null;
  const currentQueueError = requestsQuery.error ? getCertificatesErrorMessage(requestsQuery.error) : null;

  const statusClasses: Record<AdminCertificateRequestStatus, string> = {
    Submitted: "bg-amber-500/15 text-amber-300 border border-amber-500/30",
    Approved: "bg-sky-500/15 text-sky-300 border border-sky-500/30",
    Rejected: "bg-rose-500/15 text-rose-300 border border-rose-500/30",
    Executed: "bg-emerald-500/15 text-emerald-300 border border-emerald-500/30",
    Unknown: "bg-zinc-500/15 text-zinc-300 border border-zinc-500/30",
  };

  return (
    <section className="space-y-6">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">Fund Certificate Requests</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          Maker-checker workflow for specialist certificate issuance and redemption.
        </p>
      </div>

      <div className="grid gap-4 md:grid-cols-5">
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Total requests</p>
          <p className="mt-2 text-2xl font-bold text-white">{stats.total}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Submitted</p>
          <p className="mt-2 text-2xl font-bold text-amber-300">{stats.submitted}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Approved</p>
          <p className="mt-2 text-2xl font-bold text-sky-300">{stats.approved}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Rejected</p>
          <p className="mt-2 text-2xl font-bold text-rose-300">{stats.rejected}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Executed</p>
          <p className="mt-2 text-2xl font-bold text-emerald-300">{stats.executed}</p>
        </div>
      </div>

      <div className="grid gap-4 lg:grid-cols-5">
        <div className="mg-card space-y-4 lg:col-span-3">
          <h3 className="text-sm font-semibold text-white">Request operations</h3>
          <p className="text-sm text-[var(--mg-text-secondary)]">
            Create issuance/redemption requests in a dedicated modal to keep this management screen focused on review and approvals.
          </p>
          <div className="flex items-center gap-3">
            <button
              className="mg-btn-primary px-4 py-2 text-sm"
              onClick={() => setIsCreateModalOpen(true)}
            >
              New Certificate Request
            </button>
            {createMutation.isSuccess && (
              <span className="text-xs text-emerald-300">Last request submitted successfully.</span>
            )}
          </div>
        </div>

        <div className="mg-card lg:col-span-2 space-y-3">
          <h3 className="text-sm font-semibold text-white">Investor position</h3>
          <p className="text-xs text-[var(--mg-text-muted)]">
            {selectedInvestorId ? `Investor: ${selectedInvestorId}` : "Select or filter by investor to view position and movements."}
          </p>
          <p className="text-3xl font-bold text-white">
            {positionQuery.data ? positionQuery.data.unitsBalance.toLocaleString("en-US") : "--"}
          </p>
          {positionQuery.data && (
            <div className="grid grid-cols-2 gap-2 text-xs text-[var(--mg-text-secondary)]">
              <span>Total fund units</span>
              <span className="text-right text-white font-semibold">
                {positionQuery.data.totalFundUnitsOutstanding.toLocaleString("en-US")}
              </span>
              <span>Ownership</span>
              <span className="text-right text-white font-semibold">
                {positionQuery.data.ownershipPercentage.toLocaleString("en-US", { maximumFractionDigits: 4 })}%
              </span>
            </div>
          )}
          {positionQuery.error && <p className="text-xs text-rose-400">{getCertificatesErrorMessage(positionQuery.error)}</p>}
          {positionQuery.data && (
            <p className="text-xs text-[var(--mg-text-secondary)]">Updated: {new Date(positionQuery.data.updatedAtUtc).toLocaleString()}</p>
          )}
        </div>
      </div>

      <div className="mg-card space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="text-sm font-semibold text-white">Cap table</h3>
            <p className="text-xs text-[var(--mg-text-muted)]">
              Holders for fund <span className="text-white">{effectiveFundId}</span> (selected in request form).
            </p>
          </div>
          <button
            type="button"
            className="mg-btn-secondary px-3 py-1.5 text-xs"
            disabled={!capTableQuery.data?.items.length}
            onClick={() => capTableQuery.data && downloadCapTableCsv(capTableQuery.data)}
          >
            Export CSV
          </button>
        </div>
        {capTableQuery.isLoading && <p className="text-sm text-[var(--mg-text-muted)]">Loading cap table…</p>}
        {capTableQuery.error && <p className="text-xs text-rose-400">{getCertificatesErrorMessage(capTableQuery.error)}</p>}
        {capTableQuery.data && (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[640px] text-sm">
              <thead>
                <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                  <th className="py-2 pr-4">Investor</th>
                  <th className="py-2 pr-4">Units</th>
                  <th className="py-2 pr-4">Total fund</th>
                  <th className="py-2 pr-4">Ownership %</th>
                  <th className="py-2 pr-4">Updated</th>
                </tr>
              </thead>
              <tbody>
                {capTableQuery.data.items.length === 0 && (
                  <tr>
                    <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                      No holders with positive units.
                    </td>
                  </tr>
                )}
                {capTableQuery.data.items.map((row) => (
                  <tr key={row.investorId} className="border-b border-white/5">
                    <td className="py-2 pr-4 font-mono text-xs text-white">{row.investorId}</td>
                    <td className="py-2 pr-4 text-white">{row.unitsBalance.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4 text-white">{row.totalFundUnitsOutstanding.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4 text-white">
                      {row.ownershipPercentage.toLocaleString("en-US", { maximumFractionDigits: 4 })}%
                    </td>
                    <td className="py-2 pr-4 text-[var(--mg-text-secondary)]">{new Date(row.updatedAtUtc).toLocaleString()}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="mg-card space-y-3">
        <h3 className="text-sm font-semibold text-white">Ledger reconciliation</h3>
        <p className="text-xs text-[var(--mg-text-muted)]">
          Sum of position rows vs net issuance/redemption movements per fund.
        </p>
        {ledgerReconciliationQuery.isLoading && <p className="text-sm text-[var(--mg-text-muted)]">Loading…</p>}
        {ledgerReconciliationQuery.error && (
          <p className="text-xs text-rose-400">{getCertificatesErrorMessage(ledgerReconciliationQuery.error)}</p>
        )}
        {ledgerReconciliationQuery.data && (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[560px] text-sm">
              <thead>
                <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                  <th className="py-2 pr-4">Fund</th>
                  <th className="py-2 pr-4">Positions Σ</th>
                  <th className="py-2 pr-4">Movements net</th>
                  <th className="py-2 pr-4">OK</th>
                </tr>
              </thead>
              <tbody>
                {ledgerReconciliationQuery.data.map((row) => (
                  <tr key={row.fundId} className="border-b border-white/5">
                    <td className="py-2 pr-4 font-mono text-xs text-white">{row.fundId}</td>
                    <td className="py-2 pr-4 text-white">{row.positionsSumUnits.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4 text-white">{row.movementsNetUnits.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4">
                      <span
                        className={
                          row.isConsistent
                            ? "text-emerald-300 font-semibold"
                            : "text-rose-300 font-semibold"
                        }
                      >
                        {row.isConsistent ? "Yes" : "No"}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="mg-card space-y-4">
        <h3 className="text-sm font-semibold text-white">Request queue</h3>
        <div className="grid gap-3 md:grid-cols-4">
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value as AdminCertificateRequestStatus | "")}
            className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
          >
            <option value="">All statuses</option>
            <option value="Submitted">Submitted</option>
            <option value="Approved">Approved</option>
            <option value="Rejected">Rejected</option>
            <option value="Executed">Executed</option>
          </select>
          <input
            value={selectedInvestorId}
            onChange={(e) => setSelectedInvestorId(e.target.value)}
            placeholder="Filter by Investor Id (GUID)"
            className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
          />
        </div>

        {currentQueueError && (
          <div className="rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-2 text-xs text-rose-300">
            {currentQueueError}
          </div>
        )}
        <div className="overflow-x-auto">
          <table className="w-full min-w-[1200px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                <th className="py-2 pr-4">Request</th>
                <th className="py-2 pr-4">Investor</th>
                <th className="py-2 pr-4">Type</th>
                <th className="py-2 pr-4">Units</th>
                <th className="py-2 pr-4">Amount</th>
                <th className="py-2 pr-4">Reference</th>
                <th className="py-2 pr-4">Status</th>
                <th className="py-2 pr-4">Created</th>
                <th className="py-2 pr-4">Reviewed</th>
                <th className="py-2 pr-4">Executed</th>
                <th className="py-2 pr-4">Decision Note</th>
                <th className="py-2 pr-4">Actions</th>
              </tr>
            </thead>
            <tbody>
              {requestsQuery.isLoading && (
                <tr>
                  <td colSpan={12} className="py-6 text-center text-[var(--mg-text-muted)]">
                    Loading requests...
                  </td>
                </tr>
              )}
              {requestsQuery.error && !requestsQuery.isLoading && (
                <tr>
                  <td colSpan={12} className="py-6 text-center text-rose-400">
                    {currentQueueError}
                  </td>
                </tr>
              )}
              {!requestsQuery.isLoading && !requestsQuery.error && (requestsQuery.data?.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={12} className="py-6 text-center text-[var(--mg-text-muted)]">
                    No requests found.
                  </td>
                </tr>
              )}
              {requestsQuery.data?.map((r) => (
                <tr
                  key={r.requestId}
                  className={`border-b border-white/5 ${selectedRequestId === r.requestId ? "bg-white/5" : ""}`}
                  onClick={() => setSelectedRequestId(r.requestId)}
                >
                  <td className="py-3 pr-4 font-mono text-xs text-white">{r.requestId}</td>
                  <td className="py-3 pr-4 font-mono text-xs text-white">{r.investorId}</td>
                  <td className="py-3 pr-4 text-white">{r.type}</td>
                  <td className="py-3 pr-4 text-white">{r.units.toLocaleString("en-US")}</td>
                  <td className="py-3 pr-4 text-white">
                    {new Intl.NumberFormat("vi-VN", { style: "currency", currency: r.currency }).format(r.amount)}
                  </td>
                  <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-secondary)]">{r.referenceId || "-"}</td>
                  <td className="py-3 pr-4">
                    <span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-semibold ${statusClasses[r.status]}`}>
                      {r.status}
                    </span>
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(r.createdAtUtc).toLocaleString()}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">
                    {r.reviewedAtUtc ? new Date(r.reviewedAtUtc).toLocaleString() : "-"}
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">
                    {r.executedAtUtc ? new Date(r.executedAtUtc).toLocaleString() : "-"}
                  </td>
                  <td className="py-3 pr-4">
                    {r.status === "Submitted" || r.status === "Approved" ? (
                      <input
                        value={decisionNotesByRequest[r.requestId] ?? ""}
                        onChange={(e) =>
                          setDecisionNotesByRequest((prev) => ({
                            ...prev,
                            [r.requestId]: e.target.value,
                          }))
                        }
                        onClick={(e) => e.stopPropagation()}
                        placeholder={r.status === "Approved" ? "Execution note (optional)" : "Reason for decision"}
                        className="h-9 w-full min-w-[220px] rounded-lg border border-white/10 bg-black/30 px-3 text-xs text-white"
                      />
                    ) : (
                      <span className="text-xs text-[var(--mg-text-secondary)]">{r.note || "-"}</span>
                    )}
                  </td>
                  <td className="py-3 pr-4">
                    {r.status === "Submitted" ? (
                      <div className="flex gap-2">
                        <button
                          className="mg-btn-primary px-3 py-1.5 text-xs"
                          disabled={
                            currentActionRequestId === r.requestId ||
                            approveMutation.isPending ||
                            rejectMutation.isPending ||
                            executeMutation.isPending
                          }
                          onClick={(e) => {
                            e.stopPropagation();
                            setCurrentActionRequestId(r.requestId);
                            approveMutation.mutate(
                              { requestId: r.requestId, payload: { note: (decisionNotesByRequest[r.requestId] || "").trim() || undefined } },
                              {
                                onSettled: () => setCurrentActionRequestId(null),
                                onError: (err) => console.error('Approve error:', err),
                              }
                            );
                          }}
                        >
                          {currentActionRequestId === r.requestId && approveMutation.isPending ? "Approving..." : "Approve"}
                        </button>
                        <button
                          className="mg-btn-secondary px-3 py-1.5 text-xs"
                          disabled={
                            currentActionRequestId === r.requestId ||
                            approveMutation.isPending ||
                            rejectMutation.isPending ||
                            executeMutation.isPending ||
                            !(decisionNotesByRequest[r.requestId] || "").trim()
                          }
                          onClick={(e) => {
                            e.stopPropagation();
                            setCurrentActionRequestId(r.requestId);
                            rejectMutation.mutate(
                              { requestId: r.requestId, payload: { note: (decisionNotesByRequest[r.requestId] || "").trim() } },
                              {
                                onSettled: () => setCurrentActionRequestId(null),
                                onError: (err) => console.error('Reject error:', err),
                              }
                            );
                          }}
                        >
                          {currentActionRequestId === r.requestId && rejectMutation.isPending ? "Rejecting..." : "Reject"}
                        </button>
                      </div>
                    ) : r.status === "Approved" ? (
                      <button
                        className="mg-btn-primary px-3 py-1.5 text-xs"
                        disabled={
                          currentActionRequestId === r.requestId ||
                          approveMutation.isPending ||
                          rejectMutation.isPending ||
                          executeMutation.isPending
                        }
                        onClick={(e) => {
                          e.stopPropagation();
                          setCurrentActionRequestId(r.requestId);
                          executeMutation.mutate(
                            {
                              requestId: r.requestId,
                              payload: { note: (decisionNotesByRequest[r.requestId] || "").trim() || undefined },
                            },
                            {
                              onSettled: () => setCurrentActionRequestId(null),
                              onError: (err) => console.error('Execute error:', err),
                            }
                          );
                        }}
                      >
                        {currentActionRequestId === r.requestId && executeMutation.isPending ? "Executing..." : "Execute"}
                      </button>
                    ) : (
                      <span className="text-xs text-[var(--mg-text-muted)]">-</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="mg-card">
        <h3 className="text-sm font-semibold text-white">Request details</h3>
        {!selectedRequest && (
          <p className="mt-3 text-sm text-[var(--mg-text-muted)]">Select a request row to inspect submitted/review metadata.</p>
        )}
        {selectedRequest && (
          <div className="mt-3 grid gap-3 md:grid-cols-2 text-xs">
            <p className="text-[var(--mg-text-secondary)]">Request: <span className="text-white font-mono">{selectedRequest.requestId}</span></p>
            <p className="text-[var(--mg-text-secondary)]">Investor: <span className="text-white font-mono">{selectedRequest.investorId}</span></p>
            <p className="text-[var(--mg-text-secondary)]">Submitted By: <span className="text-white font-mono">{selectedRequest.submittedBy}</span></p>
            <p className="text-[var(--mg-text-secondary)]">Reviewed By: <span className="text-white font-mono">{selectedRequest.reviewedBy || "-"}</span></p>
            <p className="text-[var(--mg-text-secondary)]">Executed Movement: <span className="text-white font-mono">{selectedRequest.executedMovementId || "-"}</span></p>
            <p className="text-[var(--mg-text-secondary)]">Note: <span className="text-white">{selectedRequest.note || "-"}</span></p>
          </div>
        )}
      </div>

      <div className="mg-card">
        <h3 className="text-sm font-semibold text-white">Movement history</h3>
        {!selectedInvestorId && (
          <p className="mt-3 text-sm text-[var(--mg-text-muted)]">Set an investor filter to load movement history.</p>
        )}
        {selectedInvestorId && movementsQuery.error && (
          <p className="mt-3 text-sm text-rose-400">{getCertificatesErrorMessage(movementsQuery.error)}</p>
        )}
        {selectedInvestorId && !movementsQuery.error && (
          <div className="mt-3 overflow-x-auto">
            <table className="w-full min-w-[900px] text-sm">
              <thead>
                <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                  <th className="py-2 pr-4">Movement</th>
                  <th className="py-2 pr-4">Type</th>
                  <th className="py-2 pr-4">Units</th>
                  <th className="py-2 pr-4">Amount</th>
                  <th className="py-2 pr-4">Reference</th>
                  <th className="py-2 pr-4">Occurred</th>
                </tr>
              </thead>
              <tbody>
                {movementsQuery.isLoading && (
                  <tr>
                    <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">Loading movements...</td>
                  </tr>
                )}
                {!movementsQuery.isLoading && (movementsQuery.data?.length ?? 0) === 0 && (
                  <tr>
                    <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">No movements found.</td>
                  </tr>
                )}
                {movementsQuery.data?.map((m) => (
                  <tr key={m.movementId} className="border-b border-white/5">
                    <td className="py-3 pr-4 font-mono text-xs text-white">{m.movementId}</td>
                    <td className="py-3 pr-4 text-white">{m.type}</td>
                    <td className="py-3 pr-4 text-white">{m.units.toLocaleString("en-US")}</td>
                    <td className="py-3 pr-4 text-white">
                      {new Intl.NumberFormat("vi-VN", { style: "currency", currency: m.currency }).format(m.amount)}
                    </td>
                    <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{m.referenceId || "-"}</td>
                    <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(m.occurredAtUtc).toLocaleString()}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {isCreateModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" onClick={() => setIsCreateModalOpen(false)}>
          <div className="mg-card w-full max-w-3xl space-y-4" onClick={(e) => e.stopPropagation()}>
            <div className="flex items-center justify-between gap-3">
              <h3 className="text-sm font-semibold text-white">Create request</h3>
              <button className="mg-btn-secondary px-3 py-1.5 text-xs" onClick={() => setIsCreateModalOpen(false)}>
                Close
              </button>
            </div>
            <div className="grid gap-3 md:grid-cols-3">
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Investor</span>
                <select
                  value={investorId}
                  onChange={(e) => setInvestorId(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                >
                  <option value="">
                    {investorsQuery.isLoading ? "Loading investors..." : "Select investor"}
                  </option>
                  {(investorsQuery.data?.items ?? []).map((investor) => (
                    <option key={String(investor.id)} value={String(investor.id)}>
                      {investor.fullName} ({investor.email})
                    </option>
                  ))}
                </select>
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Fund</span>
                <select
                  value={effectiveFundId}
                  onChange={(e) => setFundId(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  disabled={fundsSummaryQuery.isLoading || availableFunds.length === 0}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                >
                  {availableFunds.length === 0 ? (
                    <option value="">{fundsSummaryQuery.isLoading ? "Loading funds..." : "No funds available"}</option>
                  ) : (
                    availableFunds.map((fund) => (
                      <option key={fund.fundId} value={fund.fundId}>
                        {fund.name} ({fund.fundId})
                      </option>
                    ))
                  )}
                </select>
                {availableFunds.length === 0 && !fundsSummaryQuery.isLoading && (
                  <span className="text-[11px] text-amber-300">
                    No active funds found. Create a fund in the Funds screen first.
                  </span>
                )}
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Type</span>
                <select
                  value={type}
                  onChange={(e) => setType(e.target.value as "Issuance" | "Redemption")}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                >
                  <option value="Issuance">Issuance</option>
                  <option value="Redemption">Redemption</option>
                </select>
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Units</span>
                <input
                  value={units}
                  onChange={(e) => setUnits(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  type="number"
                  min="0"
                  step="0.000001"
                  placeholder="0"
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Amount (VND)</span>
                <input
                  value={amount}
                  onChange={(e) => setAmount(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  type="number"
                  min="0"
                  step="1"
                  placeholder="0"
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Note</span>
                <input
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                  placeholder="Optional note"
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
              <label className="flex flex-col gap-1 md:col-span-2">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">Reference id (e.g. payment)</span>
                <input
                  value={createReferenceId}
                  onChange={(e) => setCreateReferenceId(e.target.value)}
                  placeholder="Optional external reference"
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
            </div>
            {formTouched && !isCreateFormValid && (
              <p className="text-xs text-rose-400">
                Please select an investor, select a fund, and enter units/amount greater than zero.
              </p>
            )}
            {createMutation.error && (
              <p className="text-xs text-rose-400">
                {getCertificatesErrorMessage(createMutation.error)}
              </p>
            )}
            <div className="flex justify-end">
              <button
                className="mg-btn-primary px-4 py-2 text-sm"
                disabled={createMutation.isPending || !isCreateFormValid}
                onClick={() => {
                  setFormTouched(true);
                  if (!isCreateFormValid) return;
                  createMutation.mutate(
                    {
                      investorId: resolvedInvestorGuid ?? investorId.trim(),
                      fundId: effectiveFundId,
                      type,
                      units: createUnits,
                      amount: createAmount,
                      currency: "VND",
                      note: note.trim() || undefined,
                      referenceId: createReferenceId.trim() || undefined,
                      idempotencyKey: crypto.randomUUID(),
                    },
                    {
                      onSuccess: () => setIsCreateModalOpen(false),
                    }
                  );
                }}
              >
                {createMutation.isPending ? "Submitting..." : "Submit Request"}
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
