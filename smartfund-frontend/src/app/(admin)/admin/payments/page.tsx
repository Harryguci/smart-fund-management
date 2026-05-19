"use client";

import { useCallback, useMemo, useState } from "react";
import { useTranslations } from "next-intl";
import { PageHeader } from "@/components/layout/page-header";
import { useAdminInvestors } from "@/features/admin/queries/use-admin-investors";
import {
  useAdminDepositHistory,
  useConfirmManualDeposit,
  usePendingManualDeposits,
  useRecordOfflineDeposit,
  useRejectManualDeposit,
} from "@/features/payment/queries/use-payment-queries";
import { MoneyInput } from "@/components/money-input";
import { ApiError } from "@/lib/api/errors";
import { PaymentStatus, type PaymentTransaction } from "@/lib/api/payment-types";
import type { InvestorDto } from "@/lib/api/investor-types";

type TabId = "pending" | "record" | "history";

function formatMoney(amount: number, currency: string) {
  return new Intl.NumberFormat("vi-VN", { style: "currency", currency }).format(amount);
}

function statusBadgeClass(status: PaymentStatus) {
  switch (status) {
    case PaymentStatus.Completed:
      return "bg-emerald-500/15 text-emerald-300 border-emerald-500/30";
    case PaymentStatus.Failed:
    case PaymentStatus.Cancelled:
      return "bg-rose-500/15 text-rose-300 border-rose-500/30";
    case PaymentStatus.Processing:
      return "bg-sky-500/15 text-sky-300 border-sky-500/30";
    default:
      return "bg-amber-500/15 text-amber-300 border-amber-500/30";
  }
}

function flowBadgeClass(flow?: string | null) {
  switch (flow?.toLowerCase()) {
    case "checkout":
      return "border-[var(--mg-accent-start)]/30 bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]";
    case "vietqr":
      return "border-emerald-500/30 bg-emerald-500/10 text-emerald-300";
    case "offline":
      return "border-violet-500/30 bg-violet-500/10 text-violet-300";
    default:
      return "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)]";
  }
}

function flowLabel(flow: string | null | undefined, t: ReturnType<typeof useTranslations<"AdminPayments">>) {
  switch (flow?.toLowerCase()) {
    case "checkout":
      return t("flowCheckout");
    case "vietqr":
      return t("flowVietQr");
    case "offline":
      return t("flowOffline");
    default:
      return flow ?? t("flowUnknown");
  }
}

function DepositFlowBadge({
  flow,
  t,
}: {
  flow?: string | null;
  t: ReturnType<typeof useTranslations<"AdminPayments">>;
}) {
  if (!flow) return null;
  return (
    <span
      className={`inline-flex rounded-full border px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider ${flowBadgeClass(flow)}`}
    >
      {flowLabel(flow, t)}
    </span>
  );
}

function DepositReviewRow({
  tx,
  investorName,
  onConfirm,
  onReject,
  confirming,
  rejecting,
  actionError,
}: {
  tx: PaymentTransaction;
  investorName?: string;
  onConfirm: (note: string, evidence: string) => void;
  onReject: (note: string, evidence: string) => void;
  confirming: boolean;
  rejecting: boolean;
  actionError: string | null;
}) {
  const t = useTranslations("AdminPayments");
  const [reviewNote, setReviewNote] = useState("");
  const [evidenceReference, setEvidenceReference] = useState("");

  return (
    <div className="rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4 space-y-3">
      <DepositSummary tx={tx} investorName={investorName} t={t} />
      <div className="grid gap-3 md:grid-cols-2">
        <input
          value={reviewNote}
          onChange={(e) => setReviewNote(e.target.value)}
          placeholder={t("reviewNote")}
          className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)]"
        />
        <input
          value={evidenceReference}
          onChange={(e) => setEvidenceReference(e.target.value)}
          placeholder={t("evidenceRef")}
          className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)]"
        />
      </div>
      {actionError && <p className="text-xs text-rose-400">{actionError}</p>}
      <div className="flex gap-2">
        <button
          type="button"
          className="mg-btn-primary px-4 py-2 text-xs"
          disabled={confirming || rejecting}
          onClick={() => onConfirm(reviewNote, evidenceReference)}
        >
          {confirming ? t("confirming") : t("confirmApprove")}
        </button>
        <button
          type="button"
          className="mg-btn-secondary px-4 py-2 text-xs"
          disabled={confirming || rejecting}
          onClick={() => onReject(reviewNote, evidenceReference)}
        >
          {rejecting ? t("rejecting") : t("reject")}
        </button>
      </div>
    </div>
  );
}

function DepositSummary({
  tx,
  investorName,
  t,
}: {
  tx: PaymentTransaction;
  investorName?: string;
  t: ReturnType<typeof useTranslations<"AdminPayments">>;
}) {
  return (
    <div className="grid gap-2 md:grid-cols-2">
      <p className="text-xs text-[var(--mg-text-muted)] md:col-span-2">
        {t("investor")}{" "}
        <span className="text-[var(--mg-text-primary)] font-semibold">
          {investorName ?? t("unknownInvestor")}
        </span>
        <span className="ml-2 font-mono text-[10px] text-[var(--mg-text-muted)]">{tx.investorId}</span>
      </p>
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("transaction")}{" "}
        <span className="text-[var(--mg-text-primary)] font-mono">{tx.transactionId}</span>
      </p>
      <p className="text-sm text-[var(--mg-text-primary)] font-semibold">
        {t("amount")} {formatMoney(tx.amount, tx.currency)}
      </p>
      <div className="flex flex-wrap items-center gap-2">
        <span
          className={`inline-flex rounded-full border px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider ${statusBadgeClass(tx.status)}`}
        >
          {tx.status}
        </span>
        <DepositFlowBadge flow={tx.depositFlow} t={t} />
        {tx.requiresManualReview && (
          <span className="inline-flex rounded-full border border-amber-500/30 bg-amber-500/10 px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider text-amber-300">
            {t("manualReview")}
          </span>
        )}
      </div>
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("provider")}: {tx.provider}
      </p>
      {tx.transferReference && (
        <p className="text-xs text-[var(--mg-text-muted)] md:col-span-2">
          {t("transferRef")}:{" "}
          <span className="text-[var(--mg-text-primary)] font-mono">{tx.transferReference}</span>
        </p>
      )}
      {tx.providerRawStatus && (
        <p className="text-xs text-[var(--mg-text-muted)] md:col-span-2">
          {t("providerStatus")}: {tx.providerRawStatus}
        </p>
      )}
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("created")} {new Date(tx.initiatedAt).toLocaleString()}
      </p>
      {tx.completedAt && (
        <p className="text-xs text-[var(--mg-text-muted)]">
          {t("completed")} {new Date(tx.completedAt).toLocaleString()}
        </p>
      )}
    </div>
  );
}

function RecordOfflineDepositForm({ onRecorded }: { onRecorded: () => void }) {
  const t = useTranslations("AdminPayments");
  const [search, setSearch] = useState("");
  const [selectedInvestor, setSelectedInvestor] = useState<InvestorDto | null>(null);
  const [amount, setAmount] = useState(100000);
  const [reviewNote, setReviewNote] = useState("");
  const [evidenceReference, setEvidenceReference] = useState("");
  const [bankReference, setBankReference] = useState("");
  const [receivedDate, setReceivedDate] = useState("");
  const [formError, setFormError] = useState<string | null>(null);

  const investorsQuery = useAdminInvestors({
    filter: search.trim() || undefined,
    skipCount: 0,
    maxResultCount: 12,
    sorting: "CreationTime desc",
  });

  const recordMutation = useRecordOfflineDeposit();

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setFormError(null);

    if (!selectedInvestor?.userId) {
      setFormError(t("recordSelectInvestor"));
      return;
    }
    if (amount < 10000) {
      setFormError(t("recordMinAmount"));
      return;
    }

    recordMutation.mutate(
      {
        investorId: selectedInvestor.userId,
        amount,
        currency: "VND",
        reviewNote: reviewNote || undefined,
        evidenceReference: evidenceReference || undefined,
        bankReference: bankReference || undefined,
        receivedAtUtc: receivedDate
          ? new Date(`${receivedDate}T00:00:00.000Z`).toISOString()
          : undefined,
      },
      {
        onSuccess: () => {
          setSelectedInvestor(null);
          setSearch("");
          setReviewNote("");
          setEvidenceReference("");
          setBankReference("");
          setReceivedDate("");
          onRecorded();
        },
        onError: (err) => {
          if (err instanceof ApiError && err.message) {
            setFormError(err.message);
          } else if (err instanceof Error) {
            setFormError(err.message);
          } else {
            setFormError(t("recordFailed"));
          }
        },
      },
    );
  };

  return (
    <form onSubmit={handleSubmit} className="mg-card space-y-4">
      <div>
        <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">{t("recordTitle")}</h3>
        <p className="text-xs text-[var(--mg-text-muted)] mt-1">{t("recordHelp")}</p>
      </div>

      <div className="space-y-2">
        <label className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
          {t("recordSearchInvestor")}
        </label>
        <input
          value={search}
          onChange={(e) => {
            setSearch(e.target.value);
            setSelectedInvestor(null);
          }}
          placeholder={t("recordSearchPlaceholder")}
          className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
        />
        {search.trim() && !selectedInvestor && (
          <ul className="rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] divide-y divide-[var(--mg-border-ghost)] max-h-48 overflow-y-auto">
            {investorsQuery.isLoading && (
              <li className="px-3 py-2 text-xs text-[var(--mg-text-muted)]">{t("loading")}</li>
            )}
            {investorsQuery.data?.items.map((investor) => (
              <li key={investor.id}>
                <button
                  type="button"
                  className="w-full px-3 py-2 text-left text-sm hover:bg-[var(--mg-border-ghost)]"
                  onClick={() => {
                    setSelectedInvestor(investor);
                    setSearch(investor.fullName);
                  }}
                >
                  <span className="font-semibold text-[var(--mg-text-primary)]">{investor.fullName}</span>
                  <span className="ml-2 text-xs text-[var(--mg-text-muted)]">{investor.email}</span>
                </button>
              </li>
            ))}
            {!investorsQuery.isLoading && investorsQuery.data?.items.length === 0 && (
              <li className="px-3 py-2 text-xs text-[var(--mg-text-muted)]">{t("recordNoInvestors")}</li>
            )}
          </ul>
        )}
        {selectedInvestor && (
          <p className="text-xs text-emerald-300">
            {t("recordSelected")}: {selectedInvestor.fullName}
          </p>
        )}
      </div>

      <div className="grid gap-4 md:grid-cols-2">
        <div className="space-y-2">
          <label className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("recordAmount")}
          </label>
          <MoneyInput
            value={amount}
            onChange={(raw) => setAmount(raw === "" ? 0 : Number(raw))}
            allowDecimals={false}
            className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm font-mono text-[var(--mg-text-primary)]"
          />
        </div>
        <div className="space-y-2">
          <label className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("recordReceivedDate")}
          </label>
          <input
            type="date"
            value={receivedDate}
            onChange={(e) => setReceivedDate(e.target.value)}
            className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
          />
        </div>
        <input
          value={bankReference}
          onChange={(e) => setBankReference(e.target.value)}
          placeholder={t("recordBankRef")}
          className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
        />
        <input
          value={evidenceReference}
          onChange={(e) => setEvidenceReference(e.target.value)}
          placeholder={t("evidenceRef")}
          className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
        />
        <textarea
          value={reviewNote}
          onChange={(e) => setReviewNote(e.target.value)}
          placeholder={t("reviewNote")}
          rows={2}
          className="md:col-span-2 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
        />
      </div>

      {formError && <p className="text-xs text-rose-400">{formError}</p>}

      <button
        type="submit"
        className="mg-btn-primary px-4 py-2 text-xs"
        disabled={recordMutation.isPending}
      >
        {recordMutation.isPending ? t("recordSubmitting") : t("recordSubmit")}
      </button>
    </form>
  );
}

export default function AdminPaymentsPage() {
  const t = useTranslations("AdminPayments");
  const [activeTab, setActiveTab] = useState<TabId>("pending");
  const [historyStatus, setHistoryStatus] = useState<PaymentStatus | "">("");
  const [historyFlow, setHistoryFlow] = useState("");
  const [actionError, setActionError] = useState<{
    transactionId: string;
    message: string;
  } | null>(null);

  const pendingQuery = usePendingManualDeposits(100);
  const investorsDirectoryQuery = useAdminInvestors({
    skipCount: 0,
    maxResultCount: 500,
    sorting: "CreationTime desc",
  });

  const investorNameByUserId = useMemo(() => {
    const map = new Map<string, string>();
    investorsDirectoryQuery.data?.items.forEach((inv) => {
      map.set(inv.userId, inv.fullName);
    });
    return map;
  }, [investorsDirectoryQuery.data?.items]);

  const historyQuery = useAdminDepositHistory(
    {
      status: historyStatus || undefined,
      depositFlow: historyFlow || undefined,
      page: 1,
      pageSize: 100,
    },
    activeTab === "history",
  );
  const confirmMutation = useConfirmManualDeposit();
  const rejectMutation = useRejectManualDeposit();

  const getErrorMessage = useCallback(
    (error: unknown): string => {
      if (error instanceof ApiError && error.message && !error.message.startsWith("API request failed")) {
        return error.message;
      }
      if (error instanceof Error && error.message) {
        return error.message;
      }
      return t("actionFailedGeneric");
    },
    [t],
  );

  const handleConfirm = (tx: PaymentTransaction, reviewNote: string, evidenceReference: string) => {
    setActionError(null);
    confirmMutation.mutate(
      {
        transactionId: tx.transactionId,
        payload: { reviewNote, evidenceReference },
      },
      {
        onSuccess: () => setActionError(null),
        onError: (err) =>
          setActionError({ transactionId: tx.transactionId, message: getErrorMessage(err) }),
      },
    );
  };

  const handleReject = (tx: PaymentTransaction, reviewNote: string, evidenceReference: string) => {
    setActionError(null);
    rejectMutation.mutate(
      {
        transactionId: tx.transactionId,
        payload: { reviewNote, evidenceReference },
      },
      {
        onSuccess: () => setActionError(null),
        onError: (err) =>
          setActionError({ transactionId: tx.transactionId, message: getErrorMessage(err) }),
      },
    );
  };

  return (
    <section className="space-y-4">
      <PageHeader title={t("title")} description={t("subtitle")} />

      <div className="flex flex-wrap gap-2">
        <button
          type="button"
          className={`rounded-xl border px-4 py-2 text-xs font-bold uppercase tracking-wider ${
            activeTab === "pending"
              ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]"
              : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)]"
          }`}
          onClick={() => setActiveTab("pending")}
        >
          {t("tabPending")} ({pendingQuery.data?.length ?? 0})
        </button>
        <button
          type="button"
          className={`rounded-xl border px-4 py-2 text-xs font-bold uppercase tracking-wider ${
            activeTab === "record"
              ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]"
              : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)]"
          }`}
          onClick={() => setActiveTab("record")}
        >
          {t("tabRecord")}
        </button>
        <button
          type="button"
          className={`rounded-xl border px-4 py-2 text-xs font-bold uppercase tracking-wider ${
            activeTab === "history"
              ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]"
              : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)]"
          }`}
          onClick={() => setActiveTab("history")}
        >
          {t("tabHistory")}
        </button>
      </div>

      {activeTab === "record" && (
        <RecordOfflineDepositForm onRecorded={() => setActiveTab("pending")} />
      )}

      {activeTab === "pending" && (
        <div className="mg-card space-y-4">
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("pendingHelp")}</p>
          {pendingQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("loading")}</p>
          )}
          {pendingQuery.error && <p className="text-sm text-rose-400">{t("failed")}</p>}
          {pendingQuery.data?.length === 0 && !pendingQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("empty")}</p>
          )}

          {pendingQuery.data?.map((tx) => (
            <DepositReviewRow
              key={tx.transactionId}
              tx={tx}
              investorName={investorNameByUserId.get(tx.investorId)}
              confirming={confirmMutation.isPending}
              rejecting={rejectMutation.isPending}
              actionError={
                actionError?.transactionId === tx.transactionId ? actionError.message : null
              }
              onConfirm={(reviewNote, evidenceReference) =>
                handleConfirm(tx, reviewNote, evidenceReference)
              }
              onReject={(reviewNote, evidenceReference) =>
                handleReject(tx, reviewNote, evidenceReference)
              }
            />
          ))}
        </div>
      )}

      {activeTab === "history" && (
        <div className="mg-card space-y-4">
          <div className="flex flex-wrap items-center gap-3">
            <label className="text-xs font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
              {t("filterStatus")}
            </label>
            <select
              value={historyStatus}
              onChange={(e) => setHistoryStatus(e.target.value as PaymentStatus | "")}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            >
              <option value="">{t("filterAll")}</option>
              <option value={PaymentStatus.Pending}>{PaymentStatus.Pending}</option>
              <option value={PaymentStatus.Processing}>{PaymentStatus.Processing}</option>
              <option value={PaymentStatus.Completed}>{PaymentStatus.Completed}</option>
              <option value={PaymentStatus.Failed}>{PaymentStatus.Failed}</option>
              <option value={PaymentStatus.Cancelled}>{PaymentStatus.Cancelled}</option>
            </select>
            <label className="text-xs font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
              {t("filterFlow")}
            </label>
            <select
              value={historyFlow}
              onChange={(e) => setHistoryFlow(e.target.value)}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            >
              <option value="">{t("filterAllFlows")}</option>
              <option value="vietqr">{t("flowVietQr")}</option>
              <option value="checkout">{t("flowCheckout")}</option>
              <option value="offline">{t("flowOffline")}</option>
            </select>
          </div>

          {historyQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("loadingHistory")}</p>
          )}
          {historyQuery.error && <p className="text-sm text-rose-400">{t("failedHistory")}</p>}
          {historyQuery.data?.length === 0 && !historyQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("emptyHistory")}</p>
          )}

          <div className="overflow-x-auto">
            <table className="w-full min-w-[1000px] text-sm">
              <thead>
                <tr className="border-b border-[var(--mg-border)] text-left text-[var(--mg-text-muted)]">
                  <th className="py-2 pr-4">{t("colCreated")}</th>
                  <th className="py-2 pr-4">{t("colInvestor")}</th>
                  <th className="py-2 pr-4">{t("colAmount")}</th>
                  <th className="py-2 pr-4">{t("colStatus")}</th>
                  <th className="py-2 pr-4">{t("colFlow")}</th>
                  <th className="py-2 pr-4">{t("colProvider")}</th>
                  <th className="py-2 pr-4">{t("colTransferRef")}</th>
                  <th className="py-2 pr-4">{t("colReviewed")}</th>
                </tr>
              </thead>
              <tbody>
                {historyQuery.data?.map((tx) => (
                  <tr
                    key={tx.transactionId}
                    className="border-b border-[var(--mg-border-ghost)] text-[var(--mg-text-secondary)]"
                  >
                    <td className="py-3 pr-4 whitespace-nowrap">
                      {new Date(tx.initiatedAt).toLocaleString()}
                    </td>
                    <td className="py-3 pr-4 text-[var(--mg-text-primary)]">
                      <span className="block text-sm font-semibold">
                        {investorNameByUserId.get(tx.investorId) ?? t("unknownInvestor")}
                      </span>
                      <span className="font-mono text-[10px] text-[var(--mg-text-muted)]">
                        {tx.investorId}
                      </span>
                    </td>
                    <td className="py-3 pr-4 font-semibold text-[var(--mg-text-primary)]">
                      {formatMoney(tx.amount, tx.currency)}
                    </td>
                    <td className="py-3 pr-4">
                      <span
                        className={`inline-flex rounded-full border px-2 py-0.5 text-[10px] font-semibold uppercase ${statusBadgeClass(tx.status)}`}
                      >
                        {tx.status}
                      </span>
                    </td>
                    <td className="py-3 pr-4">
                      <DepositFlowBadge flow={tx.depositFlow} t={t} />
                    </td>
                    <td className="py-3 pr-4">{tx.provider}</td>
                    <td className="py-3 pr-4 font-mono text-xs">
                      {tx.transferReference || "-"}
                    </td>
                    <td className="py-3 pr-4 text-xs">
                      {tx.reviewedAt
                        ? `${new Date(tx.reviewedAt).toLocaleString()}${tx.reviewNote ? ` · ${tx.reviewNote}` : ""}`
                        : "-"}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </section>
  );
}
