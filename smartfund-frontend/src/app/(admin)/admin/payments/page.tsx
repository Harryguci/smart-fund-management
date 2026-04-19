"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import {
  useConfirmManualDeposit,
  usePendingManualDeposits,
  useRejectManualDeposit,
} from "@/features/payment/queries/use-payment-queries";

export default function AdminPaymentsPage() {
  const t = useTranslations("AdminPayments");
  const [reviewNote, setReviewNote] = useState("");
  const [evidenceReference, setEvidenceReference] = useState("");

  const pendingQuery = usePendingManualDeposits(100);
  const confirmMutation = useConfirmManualDeposit();
  const rejectMutation = useRejectManualDeposit();

  return (
    <section className="space-y-4">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">{t("title")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <div className="mg-card space-y-4">
        {pendingQuery.isLoading && <p className="text-sm text-[var(--mg-text-muted)]">{t("loading")}</p>}
        {pendingQuery.error && <p className="text-sm text-rose-400">{t("failed")}</p>}

        {pendingQuery.data?.length === 0 && <p className="text-sm text-[var(--mg-text-muted)]">{t("empty")}</p>}

        {pendingQuery.data?.map((tx) => (
          <div key={tx.transactionId} className="rounded-xl border border-white/10 bg-black/20 p-4 space-y-3">
            <div className="grid gap-2 md:grid-cols-2">
              <p className="text-xs text-[var(--mg-text-muted)]">
                {t("investor")} <span className="text-white font-mono">{tx.investorId}</span>
              </p>
              <p className="text-xs text-[var(--mg-text-muted)]">
                {t("transaction")} <span className="text-white font-mono">{tx.transactionId}</span>
              </p>
              <p className="text-sm text-white font-semibold">
                {t("amount")}{" "}
                {new Intl.NumberFormat("vi-VN", { style: "currency", currency: tx.currency }).format(tx.amount)}
              </p>
              <p className="text-xs text-[var(--mg-text-muted)]">
                {t("created")} {new Date(tx.initiatedAt).toLocaleString()}
              </p>
            </div>

            <div className="grid gap-3 md:grid-cols-2">
              <input
                value={reviewNote}
                onChange={(e) => setReviewNote(e.target.value)}
                placeholder={t("reviewNote")}
                className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white placeholder:text-white/40"
              />
              <input
                value={evidenceReference}
                onChange={(e) => setEvidenceReference(e.target.value)}
                placeholder={t("evidenceRef")}
                className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white placeholder:text-white/40"
              />
            </div>

            <div className="flex gap-2">
              <button
                className="mg-btn-primary px-4 py-2 text-xs"
                disabled={confirmMutation.isPending}
                onClick={() =>
                  confirmMutation.mutate({
                    transactionId: tx.transactionId,
                    payload: { reviewNote, evidenceReference },
                  })
                }
              >
                {t("confirmSuccess")}
              </button>
              <button
                className="mg-btn-secondary px-4 py-2 text-xs"
                disabled={rejectMutation.isPending}
                onClick={() =>
                  rejectMutation.mutate({
                    transactionId: tx.transactionId,
                    payload: { reviewNote, evidenceReference },
                  })
                }
              >
                {t("reject")}
              </button>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}
