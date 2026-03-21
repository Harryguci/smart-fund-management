"use client";

import { useState } from "react";
import {
  useConfirmManualDeposit,
  usePendingManualDeposits,
  useRejectManualDeposit,
} from "@/features/payment/queries/use-payment-queries";

export default function AdminPaymentsPage() {
  const [reviewNote, setReviewNote] = useState("");
  const [evidenceReference, setEvidenceReference] = useState("");

  const pendingQuery = usePendingManualDeposits(100);
  const confirmMutation = useConfirmManualDeposit();
  const rejectMutation = useRejectManualDeposit();

  return (
    <section className="space-y-4">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">Deposit Approvals</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          Review manual transfer deposits and confirm investor wallet top-ups.
        </p>
      </div>

      <div className="mg-card space-y-4">
        {pendingQuery.isLoading && (
          <p className="text-sm text-[var(--mg-text-muted)]">Loading pending manual deposits...</p>
        )}
        {pendingQuery.error && (
          <p className="text-sm text-rose-400">Failed to load pending deposits.</p>
        )}

        {pendingQuery.data?.length === 0 && (
          <p className="text-sm text-[var(--mg-text-muted)]">No manual deposits awaiting review.</p>
        )}

        {pendingQuery.data?.map((tx) => (
          <div key={tx.transactionId} className="rounded-xl border border-white/10 bg-black/20 p-4 space-y-3">
            <div className="grid gap-2 md:grid-cols-2">
              <p className="text-xs text-[var(--mg-text-muted)]">
                Investor: <span className="text-white font-mono">{tx.investorId}</span>
              </p>
              <p className="text-xs text-[var(--mg-text-muted)]">
                Transaction: <span className="text-white font-mono">{tx.transactionId}</span>
              </p>
              <p className="text-sm text-white font-semibold">
                Amount:{" "}
                {new Intl.NumberFormat("vi-VN", { style: "currency", currency: tx.currency }).format(tx.amount)}
              </p>
              <p className="text-xs text-[var(--mg-text-muted)]">Created: {new Date(tx.initiatedAt).toLocaleString()}</p>
            </div>

            <div className="grid gap-3 md:grid-cols-2">
              <input
                value={reviewNote}
                onChange={(e) => setReviewNote(e.target.value)}
                placeholder="Review note (optional)"
                className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white placeholder:text-white/40"
              />
              <input
                value={evidenceReference}
                onChange={(e) => setEvidenceReference(e.target.value)}
                placeholder="Evidence reference (bank txn id/screenshot link)"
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
                Confirm Success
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
                Reject
              </button>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}
