"use client";

import { useCallback, useMemo, useState } from "react";
import { useTranslations } from "next-intl";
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
import type { InvestorDto } from "@/lib/api/investor-types";
import { MoneyInput } from "@/components/money-input";
import { createIdempotencyKey } from "@/lib/idempotency";

const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function resolveCertificateInvestorId(id: string, userId: string): string | null {
  if (GUID_REGEX.test(id)) return id;
  if (GUID_REGEX.test(userId)) return userId;
  return null;
}

function buildInvestorLookup(items: InvestorDto[]): Map<string, InvestorDto> {
  const lookup = new Map<string, InvestorDto>();
  for (const investor of items) {
    const id = String(investor.id).trim();
    const userId = String(investor.userId).trim();
    const certificateId = resolveCertificateInvestorId(id, userId);
    if (id) lookup.set(id.toLowerCase(), investor);
    if (userId) lookup.set(userId.toLowerCase(), investor);
    if (certificateId) lookup.set(certificateId.toLowerCase(), investor);
  }
  return lookup;
}

function investorSecondaryLabel(investor: InvestorDto): string {
  const email = investor.email?.trim();
  if (email) return email;
  return investor.identityNumber?.trim() ?? "";
}

function formatInvestorDisplay(investor: InvestorDto): string {
  const name = investor.fullName?.trim() || "—";
  const secondary = investorSecondaryLabel(investor);
  return secondary ? `${name} (${secondary})` : name;
}

function formatInvestorDisplayById(investorId: string, lookup: Map<string, InvestorDto>): string {
  const investor = lookup.get(investorId.trim().toLowerCase());
  return investor ? formatInvestorDisplay(investor) : investorId;
}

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

export default function AdminFundCertificatesPage() {
  const t = useTranslations("Certificates");
  const tc = useTranslations("Common");
  const getCertificatesErrorMessage = useCallback(
    (error: unknown): string => {
      console.error("Certificate error:", error);
      if (error instanceof ApiError) {
        if (error.status === 404) return t("errors.api404");
        if (error.status === 403) return t("errors.forbidden");
        if (
          error.message &&
          !error.message.startsWith("API request failed")
        ) {
          return error.message;
        }
        return mapApiError(error.status, error.code);
      }
      if (error instanceof Error && error.message) {
        return error.message;
      }
      return t("errors.unexpected");
    },
    [t]
  );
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
  const [actionFeedback, setActionFeedback] = useState<{
    type: "error";
    requestId: string;
    message: string;
  } | null>(null);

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
  const selectedRequest = (requestsQuery.data ?? []).find((r) => r.requestId === selectedRequestId) ?? null;
  const effectiveInvestorId =
    selectedInvestorId.trim() || selectedRequest?.investorId?.trim() || "";
  const positionQuery = useAdminCertificatePosition(effectiveInvestorId || undefined, effectiveFundId);
  const movementsQuery = useAdminCertificateMovements(effectiveInvestorId || undefined, effectiveFundId, 1, 20);
  const capTableQuery = useFundCertificateCapTable(effectiveFundId, 1, 200);
  const ledgerReconciliationQuery = useCertificateLedgerReconciliation(undefined);

  const createMutation = useCreateAdminCertificateRequest();
  const approveMutation = useApproveAdminCertificateRequest();
  const rejectMutation = useRejectAdminCertificateRequest();
  const executeMutation = useExecuteAdminCertificateRequest();
  const selectedInvestor = (investorsQuery.data?.items ?? []).find(
    (investor) => String(investor.id).trim() === investorId.trim()
  );
  const resolvedInvestorGuid = selectedInvestor
    ? resolveCertificateInvestorId(String(selectedInvestor.id), String(selectedInvestor.userId))
    : null;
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

  const currentQueueError = requestsQuery.error ? getCertificatesErrorMessage(requestsQuery.error) : null;
  const investorLookup = useMemo(
    () => buildInvestorLookup(investorsQuery.data?.items ?? []),
    [investorsQuery.data?.items]
  );
  const formatInvestorById = useCallback(
    (id: string) => formatInvestorDisplayById(id, investorLookup),
    [investorLookup]
  );
  const selectedInvestorLabel = effectiveInvestorId ? formatInvestorById(effectiveInvestorId) : null;

  const reportActionError = useCallback(
    (requestId: string, error: unknown) => {
      setActionFeedback({
        type: "error",
        requestId,
        message: getCertificatesErrorMessage(error),
      });
    },
    [getCertificatesErrorMessage],
  );

  const clearActionFeedback = useCallback(() => setActionFeedback(null), []);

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
        <h2 className="mg-heading-lg tracking-tight">{t("title")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <div className="grid gap-4 md:grid-cols-5">
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("statTotal")}</p>
          <p className="mt-2 mg-heading-lg">{stats.total}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("statSubmitted")}</p>
          <p className="mt-2 text-2xl font-bold text-amber-300">{stats.submitted}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("statApproved")}</p>
          <p className="mt-2 text-2xl font-bold text-sky-300">{stats.approved}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("statRejected")}</p>
          <p className="mt-2 text-2xl font-bold text-rose-300">{stats.rejected}</p>
        </div>
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("statExecuted")}</p>
          <p className="mt-2 text-2xl font-bold text-emerald-300">{stats.executed}</p>
        </div>
      </div>

      {actionFeedback ? (
        <div
          role="alert"
          className="rounded-xl border border-rose-500/40 bg-rose-500/10 px-4 py-3 text-sm text-rose-200"
        >
          <div className="flex items-start justify-between gap-4">
            <div className="min-w-0 space-y-1">
              <p className="font-semibold text-rose-300">{t("errors.actionFailed")}</p>
              <p className="break-words text-rose-200/95">{actionFeedback.message}</p>
              <p className="font-mono text-[10px] text-rose-300/80">{actionFeedback.requestId}</p>
            </div>
            <button
              type="button"
              className="shrink-0 text-xs font-semibold uppercase tracking-wider text-rose-300 hover:text-rose-100"
              onClick={clearActionFeedback}
            >
              {tc("close")}
            </button>
          </div>
        </div>
      ) : null}

      <div className="grid gap-4 lg:grid-cols-5">
        <div className="mg-card space-y-4 lg:col-span-3">
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("requestOps")}</h3>
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("requestOpsHelp")}</p>
          <div className="flex items-center gap-3">
            <button
              className="mg-btn-primary px-4 py-2 text-sm"
              onClick={() => setIsCreateModalOpen(true)}
            >
              {t("newRequest")}
            </button>
            {createMutation.isSuccess && (
              <span className="text-xs text-emerald-300">{t("lastSuccess")}</span>
            )}
          </div>
        </div>

        <div className="mg-card lg:col-span-2 space-y-3">
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("investorPosition")}</h3>
          <p className="text-xs text-[var(--mg-text-muted)]">
            {effectiveInvestorId
              ? t("investorLabel", { id: selectedInvestorLabel ?? effectiveInvestorId })
              : t("selectInvestorHint")}
          </p>
          {!effectiveInvestorId ? (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("selectInvestorHint")}</p>
          ) : positionQuery.isLoading ? (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("loadingShort")}</p>
          ) : (
            <p className="text-3xl font-bold text-[var(--mg-text-primary)]">
              {(positionQuery.data?.unitsBalance ?? 0).toLocaleString("en-US")}
            </p>
          )}
          {effectiveInvestorId && positionQuery.data && (
            <div className="grid grid-cols-2 gap-2 text-xs text-[var(--mg-text-secondary)]">
              <span>{t("totalFundUnits")}</span>
              <span className="text-right text-[var(--mg-text-primary)] font-semibold">
                {positionQuery.data.totalFundUnitsOutstanding.toLocaleString("en-US")}
              </span>
              <span>{t("ownership")}</span>
              <span className="text-right text-[var(--mg-text-primary)] font-semibold">
                {positionQuery.data.ownershipPercentage.toLocaleString("en-US", { maximumFractionDigits: 4 })}%
              </span>
            </div>
          )}
          {effectiveInvestorId && positionQuery.error && (
            <p className="text-xs text-rose-400">{getCertificatesErrorMessage(positionQuery.error)}</p>
          )}
          {effectiveInvestorId && positionQuery.data && (
            <p className="text-xs text-[var(--mg-text-secondary)]">
              {t("updated", { time: new Date(positionQuery.data.updatedAtUtc).toLocaleString() })}
            </p>
          )}
        </div>
      </div>

      <div className="mg-card space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("capTable")}</h3>
            <p className="text-xs text-[var(--mg-text-muted)]">{t("capTableHelp", { fundId: effectiveFundId })}</p>
          </div>
          <button
            type="button"
            className="mg-btn-secondary px-3 py-1.5 text-xs"
            disabled={!capTableQuery.data?.items.length}
            onClick={() => capTableQuery.data && downloadCapTableCsv(capTableQuery.data)}
          >
            {t("exportCsv")}
          </button>
        </div>
        {capTableQuery.isLoading && <p className="text-sm text-[var(--mg-text-muted)]">{t("loadingCap")}</p>}
        {capTableQuery.error && <p className="text-xs text-rose-400">{getCertificatesErrorMessage(capTableQuery.error)}</p>}
        {capTableQuery.data && (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[640px] text-sm">
              <thead>
                <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                  <th className="py-2 pr-4">{t("colInvestor")}</th>
                  <th className="py-2 pr-4">{t("colUnits")}</th>
                  <th className="py-2 pr-4">{t("colTotalFund")}</th>
                  <th className="py-2 pr-4">{t("colOwnership")}</th>
                  <th className="py-2 pr-4">{t("colUpdatedAt")}</th>
                </tr>
              </thead>
              <tbody>
                {capTableQuery.data.items.length === 0 && (
                  <tr>
                    <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                      {t("noHolders")}
                    </td>
                  </tr>
                )}
                {capTableQuery.data.items.map((row) => (
                  <tr
                    key={row.investorId}
                    className={`border-b border-[var(--mg-border-ghost)] cursor-pointer hover:bg-[var(--mg-bg-subtle)] ${
                      effectiveInvestorId === row.investorId ? "bg-[var(--mg-bg-subtle)]" : ""
                    }`}
                    onClick={() => setSelectedInvestorId(row.investorId)}
                  >
                    <td className="py-2 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{row.investorId}</td>
                    <td className="py-2 pr-4 text-[var(--mg-text-primary)]">{row.unitsBalance.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4 text-[var(--mg-text-primary)]">{row.totalFundUnitsOutstanding.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4 text-[var(--mg-text-primary)]">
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
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("ledgerTitle")}</h3>
        <p className="text-xs text-[var(--mg-text-muted)]">{t("ledgerHelp")}</p>
        {ledgerReconciliationQuery.isLoading && <p className="text-sm text-[var(--mg-text-muted)]">{t("loadingShort")}</p>}
        {ledgerReconciliationQuery.error && (
          <p className="text-xs text-rose-400">{getCertificatesErrorMessage(ledgerReconciliationQuery.error)}</p>
        )}
        {ledgerReconciliationQuery.data && (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[560px] text-sm">
              <thead>
                <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                  <th className="py-2 pr-4">{t("colFund")}</th>
                  <th className="py-2 pr-4">{t("colPositionsSum")}</th>
                  <th className="py-2 pr-4">{t("colMovementsNet")}</th>
                  <th className="py-2 pr-4">{t("colOk")}</th>
                </tr>
              </thead>
              <tbody>
                {ledgerReconciliationQuery.data.map((row) => (
                  <tr key={row.fundId} className="border-b border-[var(--mg-border-ghost)]">
                    <td className="py-2 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{row.fundId}</td>
                    <td className="py-2 pr-4 text-[var(--mg-text-primary)]">{row.positionsSumUnits.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4 text-[var(--mg-text-primary)]">{row.movementsNetUnits.toLocaleString("en-US")}</td>
                    <td className="py-2 pr-4">
                      <span
                        className={
                          row.isConsistent
                            ? "text-emerald-300 font-semibold"
                            : "text-rose-300 font-semibold"
                        }
                      >
                        {row.isConsistent ? tc("yes") : tc("no")}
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
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("queueTitle")}</h3>
        <div className="grid gap-3 md:grid-cols-4">
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value as AdminCertificateRequestStatus | "")}
            className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
          >
            <option value="">{t("filterAllStatuses")}</option>
            <option value="Submitted">{t("statusSubmitted")}</option>
            <option value="Approved">{t("statusApproved")}</option>
            <option value="Rejected">{t("statusRejected")}</option>
            <option value="Executed">{t("statusExecuted")}</option>
          </select>
          <select
            value={selectedInvestorId}
            onChange={(e) => setSelectedInvestorId(e.target.value)}
            className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
          >
            <option value="">{t("filterAllInvestors")}</option>
            {(investorsQuery.data?.items ?? []).map((investor) => {
              const investorKey =
                resolveCertificateInvestorId(String(investor.id), String(investor.userId)) ?? String(investor.id);
              return (
                <option key={investorKey} value={investorKey}>
                  {formatInvestorDisplay(investor)}
                </option>
              );
            })}
          </select>
        </div>

        {currentQueueError && (
          <div className="rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-2 text-xs text-rose-300">
            {currentQueueError}
          </div>
        )}
        <div className="overflow-x-auto">
          <table className="w-full min-w-[1200px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                <th className="py-2 pr-4">{t("colRequest")}</th>
                <th className="py-2 pr-4">{t("colInvestor")}</th>
                <th className="py-2 pr-4">{t("colType")}</th>
                <th className="py-2 pr-4">{t("colUnits")}</th>
                <th className="py-2 pr-4">{t("colAmount")}</th>
                <th className="py-2 pr-4">{t("colReference")}</th>
                <th className="py-2 pr-4">{t("colStatus")}</th>
                <th className="py-2 pr-4">{t("colCreated")}</th>
                <th className="py-2 pr-4">{t("colReviewed")}</th>
                <th className="py-2 pr-4">{t("colExecuted")}</th>
                <th className="py-2 pr-4">{t("colDecisionNote")}</th>
                <th className="py-2 pr-4">{t("colActions")}</th>
              </tr>
            </thead>
            <tbody>
              {requestsQuery.isLoading && (
                <tr>
                  <td colSpan={12} className="py-6 text-center text-[var(--mg-text-muted)]">
                    {t("loadingRequests")}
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
                    {t("noRequests")}
                  </td>
                </tr>
              )}
              {requestsQuery.data?.map((r) => (
                <tr
                  key={r.requestId}
                  className={`border-b border-[var(--mg-border-ghost)] ${selectedRequestId === r.requestId ? "bg-[var(--mg-bg-subtle)]" : ""}`}
                  onClick={() => {
                    setSelectedRequestId(r.requestId);
                    setSelectedInvestorId(r.investorId);
                  }}
                >
                  <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{r.requestId}</td>
                  <td className="py-3 pr-4 text-sm text-[var(--mg-text-primary)]" title={r.investorId}>
                    {formatInvestorById(r.investorId)}
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)]">{r.type}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)]">{r.units.toLocaleString("en-US")}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)]">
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
                        placeholder={r.status === "Approved" ? t("placeholderExecNote") : t("placeholderDecisionReason")}
                        className="h-9 w-full min-w-[220px] rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)]"
                      />
                    ) : (
                      <span className="text-xs text-[var(--mg-text-secondary)]">{r.note || "-"}</span>
                    )}
                  </td>
                  <td className="py-3 pr-4 align-top">
                    {r.status === "Submitted" ? (
                      <div className="flex flex-col gap-2">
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
                                onSuccess: () => clearActionFeedback(),
                                onError: (err) => reportActionError(r.requestId, err),
                              }
                            );
                          }}
                        >
                          {currentActionRequestId === r.requestId && approveMutation.isPending ? t("approving") : t("approve")}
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
                                onSuccess: () => clearActionFeedback(),
                                onError: (err) => reportActionError(r.requestId, err),
                              }
                            );
                          }}
                        >
                          {currentActionRequestId === r.requestId && rejectMutation.isPending ? t("rejecting") : t("reject")}
                        </button>
                      </div>
                      {actionFeedback?.requestId === r.requestId && (
                        <p className="max-w-[280px] text-[10px] leading-snug text-rose-400">
                          {actionFeedback.message}
                        </p>
                      )}
                      </div>
                    ) : r.status === "Approved" ? (
                      <div className="flex flex-col gap-2">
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
                              onSuccess: () => clearActionFeedback(),
                              onError: (err) => reportActionError(r.requestId, err),
                            }
                          );
                        }}
                      >
                        {currentActionRequestId === r.requestId && executeMutation.isPending ? t("executing") : t("execute")}
                      </button>
                      {actionFeedback?.requestId === r.requestId && (
                        <p className="max-w-[280px] text-[10px] leading-snug text-rose-400">
                          {actionFeedback.message}
                        </p>
                      )}
                      </div>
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
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("detailsTitle")}</h3>
        {!selectedRequest && (
          <p className="mt-3 text-sm text-[var(--mg-text-muted)]">{t("selectRowHint")}</p>
        )}
        {selectedRequest && actionFeedback?.requestId === selectedRequest.requestId && (
          <p className="mt-3 rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-2 text-xs text-rose-300">
            {actionFeedback.message}
          </p>
        )}
        {selectedRequest && (
          <div className="mt-3 grid gap-3 md:grid-cols-2 text-xs">
            <p className="text-[var(--mg-text-secondary)]">{t("labelRequest")} <span className="text-[var(--mg-text-primary)] font-mono">{selectedRequest.requestId}</span></p>
            <p className="text-[var(--mg-text-secondary)]">
              {t("labelInvestor")}{" "}
              <span className="text-[var(--mg-text-primary)]" title={selectedRequest.investorId}>
                {formatInvestorById(selectedRequest.investorId)}
              </span>
            </p>
            <p className="text-[var(--mg-text-secondary)]">{t("labelSubmittedBy")} <span className="text-[var(--mg-text-primary)] font-mono">{selectedRequest.submittedBy}</span></p>
            <p className="text-[var(--mg-text-secondary)]">{t("labelReviewedBy")} <span className="text-[var(--mg-text-primary)] font-mono">{selectedRequest.reviewedBy || "-"}</span></p>
            <p className="text-[var(--mg-text-secondary)]">{t("labelExecutedMovement")} <span className="text-[var(--mg-text-primary)] font-mono">{selectedRequest.executedMovementId || "-"}</span></p>
            <p className="text-[var(--mg-text-secondary)]">{t("labelNote")} <span className="text-[var(--mg-text-primary)]">{selectedRequest.note || "-"}</span></p>
          </div>
        )}
      </div>

      <div className="mg-card">
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("movementTitle")}</h3>
        {!effectiveInvestorId && (
          <p className="mt-3 text-sm text-[var(--mg-text-muted)]">{t("setInvestorFilter")}</p>
        )}
        {effectiveInvestorId && movementsQuery.error && (
          <p className="mt-3 text-sm text-rose-400">{getCertificatesErrorMessage(movementsQuery.error)}</p>
        )}
        {effectiveInvestorId && !movementsQuery.error && (
          <div className="mt-3 overflow-x-auto">
            <table className="w-full min-w-[900px] text-sm">
              <thead>
                <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                  <th className="py-2 pr-4">{t("colMovement")}</th>
                  <th className="py-2 pr-4">{t("colType")}</th>
                  <th className="py-2 pr-4">{t("colUnits")}</th>
                  <th className="py-2 pr-4">{t("colAmount")}</th>
                  <th className="py-2 pr-4">{t("colReference")}</th>
                  <th className="py-2 pr-4">{t("colOccurred")}</th>
                </tr>
              </thead>
              <tbody>
                {movementsQuery.isLoading && (
                  <tr>
                    <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">{t("loadingMovements")}</td>
                  </tr>
                )}
                {!movementsQuery.isLoading && (movementsQuery.data?.length ?? 0) === 0 && (
                  <tr>
                    <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">{t("noMovements")}</td>
                  </tr>
                )}
                {movementsQuery.data?.map((m) => (
                  <tr key={m.movementId} className="border-b border-[var(--mg-border-ghost)]">
                    <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{m.movementId}</td>
                    <td className="py-3 pr-4 text-[var(--mg-text-primary)]">{m.type}</td>
                    <td className="py-3 pr-4 text-[var(--mg-text-primary)]">{m.units.toLocaleString("en-US")}</td>
                    <td className="py-3 pr-4 text-[var(--mg-text-primary)]">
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
        <div className="fixed inset-0 z-50 flex items-center justify-center mg-overlay-scrim p-4" onClick={() => setIsCreateModalOpen(false)}>
          <div className="mg-card w-full max-w-3xl space-y-4" onClick={(e) => e.stopPropagation()}>
            <div className="flex items-center justify-between gap-3">
              <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("modalCreateTitle")}</h3>
              <button className="mg-btn-secondary px-3 py-1.5 text-xs" onClick={() => setIsCreateModalOpen(false)}>
                {tc("close")}
              </button>
            </div>
            <div className="grid gap-3 md:grid-cols-3">
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelInvestorSelect")}</span>
                <select
                  value={investorId}
                  onChange={(e) => setInvestorId(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                >
                  <option value="">
                    {investorsQuery.isLoading ? t("loadingInvestors") : t("selectInvestor")}
                  </option>
                  {(investorsQuery.data?.items ?? []).map((investor) => (
                    <option key={String(investor.id)} value={String(investor.id)}>
                      {investor.fullName} ({investor.email})
                    </option>
                  ))}
                </select>
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelFundSelect")}</span>
                <select
                  value={effectiveFundId}
                  onChange={(e) => setFundId(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  disabled={fundsSummaryQuery.isLoading || availableFunds.length === 0}
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                >
                  {availableFunds.length === 0 ? (
                    <option value="">{fundsSummaryQuery.isLoading ? t("loadingFunds") : t("noFundsAvailable")}</option>
                  ) : (
                    availableFunds.map((fund) => (
                      <option key={fund.fundId} value={fund.fundId}>
                        {fund.name} ({fund.fundId})
                      </option>
                    ))
                  )}
                </select>
                {availableFunds.length === 0 && !fundsSummaryQuery.isLoading && (
                  <span className="text-[11px] text-amber-300">{t("noActiveFundsWarn")}</span>
                )}
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelType")}</span>
                <select
                  value={type}
                  onChange={(e) => setType(e.target.value as "Issuance" | "Redemption")}
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                >
                  <option value="Issuance">{t("issuance")}</option>
                  <option value="Redemption">{t("redemption")}</option>
                </select>
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelUnits")}</span>
                <input
                  value={units}
                  onChange={(e) => setUnits(e.target.value)}
                  onBlur={() => setFormTouched(true)}
                  type="number"
                  min="0"
                  step="0.000001"
                  placeholder="0"
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelAmountVnd")}</span>
                <MoneyInput
                  value={amount}
                  onChange={setAmount}
                  onBlur={() => setFormTouched(true)}
                  allowDecimals={false}
                  placeholder="0"
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelNoteField")}</span>
                <input
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                  placeholder={t("placeholderOptionalNote")}
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                />
              </label>
              <label className="flex flex-col gap-1 md:col-span-2">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("labelReferenceId")}</span>
                <input
                  value={createReferenceId}
                  onChange={(e) => setCreateReferenceId(e.target.value)}
                  placeholder={t("placeholderOptionalRef")}
                  className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                />
              </label>
            </div>
            {formTouched && !isCreateFormValid && (
              <p className="text-xs text-rose-400">{t("validationCreate")}</p>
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
                      idempotencyKey: createIdempotencyKey(),
                    },
                    {
                      onSuccess: () => setIsCreateModalOpen(false),
                    }
                  );
                }}
              >
                {createMutation.isPending ? tc("submitting") : t("submitRequestBtn")}
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
