"use client";

import { usePaymentTransactionStatus } from "@/features/payment/queries/use-payment-queries";
import { PaymentStatus } from "@/lib/api/payment-types";
import { AlertCircle, CheckCircle2, Clock, ChevronRight } from "lucide-react";
import Link from "next/link";
import { use } from "react";
import { useTranslations } from "next-intl";

export default function TransactionStatusPage({ params }: { params: Promise<{ transactionId: string }> }) {
  const { transactionId } = use(params);
  const t = useTranslations("DepositTransaction");
  const { data: transaction, isLoading, isError } = usePaymentTransactionStatus(transactionId, true);

  if (isLoading) {
    return (
      <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[50vh]">
        <div className="animate-pulse flex flex-col items-center">
          <div className="w-12 h-12 rounded-full border-2 border-[var(--mg-accent-start)] border-t-transparent animate-spin mb-4" />
          <p className="text-[var(--mg-text-primary)] font-medium">{t("loading")}</p>
        </div>
      </div>
    );
  }

  if (isError || !transaction) {
    return (
      <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[50vh]">
        <div className="mg-card max-w-md w-full text-center">
          <AlertCircle className="w-12 h-12 text-rose-500 mx-auto mb-4" />
          <h2 className="text-xl font-bold text-[var(--mg-text-primary)] mb-2">{t("notFoundTitle")}</h2>
          <p className="text-[var(--mg-text-muted)] text-sm mb-6">{t("notFoundBody")}</p>
          <Link href={"/deposit" as any} className="mg-btn-secondary inline-block py-2">
            {t("back")}
          </Link>
        </div>
      </div>
    );
  }

  const getStatusIcon = () => {
    switch (transaction.status) {
      case PaymentStatus.Completed:
        return <CheckCircle2 className="w-16 h-16 text-[var(--mg-success)]" />;
      case PaymentStatus.Failed:
      case PaymentStatus.Cancelled:
        return <AlertCircle className="w-16 h-16 text-rose-500" />;
      default:
        return <Clock className="w-16 h-16 text-yellow-500" />;
    }
  };

  const isAwaitingSpecialist =
    transaction.status === PaymentStatus.Processing &&
    transaction.requiresManualReview &&
    transaction.depositFlow?.toLowerCase() === "vietqr";

  const getStatusText = () => {
    if (isAwaitingSpecialist) {
      return { title: t("awaitingSpecialistTitle"), desc: t("awaitingSpecialistDesc") };
    }

    switch (transaction.status) {
      case PaymentStatus.Completed:
        return { title: t("successTitle"), desc: t("successDesc") };
      case PaymentStatus.Failed:
        return { title: t("failedTitle"), desc: t("failedDesc") };
      case PaymentStatus.Cancelled:
        return { title: t("cancelledTitle"), desc: t("cancelledDesc") };
      case PaymentStatus.Processing:
        return { title: t("confirmingTitle"), desc: t("confirmingDesc") };
      case PaymentStatus.Pending:
        return { title: t("waitingTitle"), desc: t("waitingDesc") };
      default:
        return { title: t("processingTitle"), desc: t("processingDesc") };
    }
  };

  const { title, desc } = getStatusText();

  return (
    <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[70vh] animate-in fade-in slide-in-from-bottom-4">
      <div className="mg-card max-w-md w-full relative overflow-hidden text-center">
        {transaction.status === PaymentStatus.Completed && (
          <div className="absolute top-0 right-0 w-64 h-64 bg-[var(--mg-success)]/10 blur-[60px] rounded-full pointer-events-none" />
        )}

        <div className="relative z-10 flex flex-col items-center">
          <div className="mb-6">{getStatusIcon()}</div>
          <h1 className="mg-heading-lg mb-2">{title}</h1>
          <p className="text-[var(--mg-text-muted)] text-sm mb-6">{desc}</p>

          <div className="w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] rounded-xl p-4 text-left mb-6 space-y-3">
            <div className="flex justify-between items-center text-sm border-b border-[var(--mg-border-ghost)] pb-3">
              <span className="text-[var(--mg-text-muted)] font-medium">{t("transactionId")}</span>
              <span className="text-[var(--mg-text-primary)] font-mono text-xs truncate max-w-[150px]" title={transaction.transactionId}>
                {transaction.transactionId}
              </span>
            </div>
            <div className="flex justify-between items-center text-sm border-b border-[var(--mg-border-ghost)] pb-3">
              <span className="text-[var(--mg-text-muted)] font-medium">{t("amount")}</span>
              <span className="text-[var(--mg-text-primary)] font-mono font-bold">
                {new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(transaction.amount)}
              </span>
            </div>
            <div className="flex justify-between items-center text-sm border-b border-[var(--mg-border-ghost)] pb-3">
              <span className="text-[var(--mg-text-muted)] font-medium">{t("method")}</span>
              <span className="text-[var(--mg-text-primary)] capitalize">{transaction.provider}</span>
            </div>
            <div className="flex justify-between items-center text-sm">
              <span className="text-[var(--mg-text-muted)] font-medium">{t("date")}</span>
              <span className="text-[var(--mg-text-primary)]">{new Date(transaction.initiatedAt).toLocaleDateString()}</span>
            </div>
          </div>

          <div className="flex flex-col gap-3 w-full">
            <Link
              href={transaction.status === PaymentStatus.Completed ? "/balances" : "/dashboard"}
              className="mg-btn-primary w-full py-3 text-sm flex items-center justify-center gap-2"
            >
              {transaction.status === PaymentStatus.Completed ? t("viewBalances") : t("returnDashboard")}
              <ChevronRight className="w-4 h-4" />
            </Link>
            {transaction.status !== PaymentStatus.Completed && (
              <Link href={"/deposit" as any} className="text-xs text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors py-2">
                {t("newDeposit")}
              </Link>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
