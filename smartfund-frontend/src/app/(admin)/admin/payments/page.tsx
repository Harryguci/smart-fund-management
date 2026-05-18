"use client";

import { useCallback, useState } from "react";
import { useTranslations } from "next-intl";
import { PageHeader } from "@/components/layout/page-header";
import {
  useAdminDepositHistory,
  useConfirmManualDeposit,
  usePendingManualDeposits,
  useRejectManualDeposit,
} from "@/features/payment/queries/use-payment-queries";
import { ApiError } from "@/lib/api/errors";
import { PaymentStatus, type PaymentTransaction } from "@/lib/api/payment-types";

type TabId = "pending" | "history";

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

function DepositReviewRow({
  tx,
  onConfirm,
  onReject,
  confirming,
  rejecting,
  actionError,
}: {
  tx: PaymentTransaction;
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
      <DepositSummary tx={tx} t={t} />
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
      {actionError && (
        <p className="text-xs text-rose-400">{actionError}</p>
      )}
      <div className="flex gap-2">
        <button
          type="button"
          className="mg-btn-primary px-4 py-2 text-xs"
          disabled={confirming || rejecting}
          onClick={() => onConfirm(reviewNote, evidenceReference)}
        >
          {confirming ? t("confirming") : t("confirmSuccess")}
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
  t,
}: {
  tx: PaymentTransaction;
  t: ReturnType<typeof useTranslations<"AdminPayments">>;
}) {
  return (
    <div className="grid gap-2 md:grid-cols-2">
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("investor")}{" "}
        <span className="text-[var(--mg-text-primary)] font-mono">{tx.investorId}</span>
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
        {tx.requiresManualReview && (
          <span className="inline-flex rounded-full border border-amber-500/30 bg-amber-500/10 px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider text-amber-300">
            {t("manualReview")}
          </span>
        )}
      </div>
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("provider")}: {tx.provider}
        {tx.depositFlow ? ` · ${tx.depositFlow}` : ""}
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

export default function AdminPaymentsPage() {
  const t = useTranslations("AdminPayments");
  const [activeTab, setActiveTab] = useState<TabId>("pending");
  const [historyStatus, setHistoryStatus] = useState<PaymentStatus | "">("");
  const [actionError, setActionError] = useState<{
    transactionId: string;
    message: string;
  } | null>(null);

  const pendingQuery = usePendingManualDeposits(100);
  const historyQuery = useAdminDepositHistory({
    status: historyStatus || undefined,
    page: 1,
    pageSize: 100,
  });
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
            activeTab === "history"
              ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]"
              : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)]"
          }`}
          onClick={() => setActiveTab("history")}
        >
          {t("tabHistory")}
        </button>
      </div>

      {activeTab === "pending" && (
        <div className="mg-card space-y-4">
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("pendingHelp")}</p>
          {pendingQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("loading")}</p>
          )}
          {pendingQuery.error && (
            <p className="text-sm text-rose-400">{t("failed")}</p>
          )}
          {pendingQuery.data?.length === 0 && !pendingQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("empty")}</p>
          )}

          {pendingQuery.data?.map((tx) => (
            <DepositReviewRow
              key={tx.transactionId}
              tx={tx}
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
          </div>

          {historyQuery.isLoading && (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("loadingHistory")}</p>
          )}
          {historyQuery.error && (
            <p className="text-sm text-rose-400">{t("failedHistory")}</p>
          )}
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
                    <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">
                      {tx.investorId}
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
                      {tx.provider}
                      {tx.depositFlow ? ` / ${tx.depositFlow}` : ""}
                    </td>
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
