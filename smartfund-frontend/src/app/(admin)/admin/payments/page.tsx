"use client";

import { useTranslations } from "next-intl";
import { PageHeader } from "@/components/layout/page-header";
import { useState } from "react";
import {
  useConfirmManualDeposit,
  usePendingManualDeposits,
  useRejectManualDeposit,
} from "@/features/payment/queries/use-payment-queries";
import type { PaymentTransaction } from "@/lib/api/payment-types";

function DepositReviewRow({
  tx,
  onConfirm,
  onReject,
  confirming,
  rejecting,
}: {
  tx: PaymentTransaction;
  onConfirm: (note: string, evidence: string) => void;
  onReject: (note: string, evidence: string) => void;
  confirming: boolean;
  rejecting: boolean;
}) {
  const t = useTranslations("AdminPayments");
  const [reviewNote, setReviewNote] = useState("");
  const [evidenceReference, setEvidenceReference] = useState("");

  return (
    <div className="rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4 space-y-3">
      <ReviewGrid tx={tx} t={t} />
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
      <div className="flex gap-2">
        <button
          type="button"
          className="mg-btn-primary px-4 py-2 text-xs"
          disabled={confirming}
          onClick={() => onConfirm(reviewNote, evidenceReference)}
        >
          {t("confirmSuccess")}
        </button>
        <button
          type="button"
          className="mg-btn-secondary px-4 py-2 text-xs"
          disabled={rejecting}
          onClick={() => onReject(reviewNote, evidenceReference)}
        >
          {t("reject")}
        </button>
      </div>
    </div>
  );
}

function ReviewGrid({
  tx,
  t,
}: {
  tx: PaymentTransaction;
  t: ReturnType<typeof useTranslations<"AdminPayments">>;
}) {
  return (
    <div className="grid gap-2 md:grid-cols-2">
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("investor")} <span className="text-[var(--mg-text-primary)] font-mono">{tx.investorId}</span>
      </p>
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("transaction")} <span className="text-[var(--mg-text-primary)] font-mono">{tx.transactionId}</span>
      </p>
      <p className="text-sm text-[var(--mg-text-primary)] font-semibold">
        {t("amount")}{" "}
        {new Intl.NumberFormat("vi-VN", { style: "currency", currency: tx.currency }).format(tx.amount)}
      </p>
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("provider")}: {tx.provider}
        {tx.depositFlow ? ` · ${tx.depositFlow}` : ""}
      </p>
      {tx.transferReference && (
        <p className="text-xs text-[var(--mg-text-muted)] md:col-span-2">
          {t("transferRef")}: <span className="text-[var(--mg-text-primary)] font-mono">{tx.transferReference}</span>
        </p>
      )}
      <p className="text-xs text-[var(--mg-text-muted)]">
        {t("created")} {new Date(tx.initiatedAt).toLocaleString()}
      </p>
    </div>
  );
}

export default function AdminPaymentsPage() {
  const t = useTranslations("AdminPayments");
  const pendingQuery = usePendingManualDeposits(100);
  const confirmMutation = useConfirmManualDeposit();
  const rejectMutation = useRejectManualDeposit();

  return (
    <section className="space-y-4">
      <PageHeader title={t("title")} description={t("subtitle")} />

      <div className="mg-card space-y-4">
        {pendingQuery.isLoading && <p className="text-sm text-[var(--mg-text-muted)]">{t("loading")}</p>}
        {pendingQuery.error && <p className="text-sm text-rose-400">{t("failed")}</p>}
        {pendingQuery.data?.length === 0 && <p className="text-sm text-[var(--mg-text-muted)]">{t("empty")}</p>}

        {pendingQuery.data?.map((tx) => (
          <DepositReviewRow
            key={tx.transactionId}
            tx={tx}
            confirming={confirmMutation.isPending}
            rejecting={rejectMutation.isPending}
            onConfirm={(reviewNote, evidenceReference) =>
              confirmMutation.mutate({
                transactionId: tx.transactionId,
                payload: { reviewNote, evidenceReference },
              })
            }
            onReject={(reviewNote, evidenceReference) =>
              rejectMutation.mutate({
                transactionId: tx.transactionId,
                payload: { reviewNote, evidenceReference },
              })
            }
          />
        ))}
      </div>
    </section>
  );
}
