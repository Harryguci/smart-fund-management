"use client";

import { usePaymentTransactionStatus } from "@/features/payment/queries/use-payment-queries";
import { PaymentStatus } from "@/lib/api/payment-types";
import { AlertCircle, CheckCircle2, Clock, Terminal, ChevronRight } from "lucide-react";
import Link from "next/link";
import { use } from "react";

export default function TransactionStatusPage({ params }: { params: Promise<{ transactionId: string }> }) {
  const { transactionId } = use(params);
  const { data: transaction, isLoading, isError } = usePaymentTransactionStatus(transactionId, true);

  // If status is final, we might want to stop polling in the hook, but for now it's fine.

  if (isLoading) {
    return (
      <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[50vh]">
        <div className="animate-pulse flex flex-col items-center">
          <div className="w-12 h-12 rounded-full border-2 border-[var(--mg-accent-start)] border-t-transparent animate-spin mb-4" />
          <p className="text-white font-medium">Loading transaction status...</p>
        </div>
      </div>
    );
  }

  if (isError || !transaction) {
    return (
      <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[50vh]">
        <div className="mg-card max-w-md w-full text-center">
          <AlertCircle className="w-12 h-12 text-rose-500 mx-auto mb-4" />
          <h2 className="text-xl font-bold text-white mb-2">Transaction Not Found</h2>
          <p className="text-[var(--mg-text-muted)] text-sm mb-6">
            We couldn't find the transaction you are looking for. It may be invalid or expired.
          </p>
          <Link href={"/deposit" as any} className="mg-btn-secondary inline-block py-2">
            Return to Deposit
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

  const getStatusText = () => {
    switch (transaction.status) {
      case PaymentStatus.Completed:
        return { title: "Deposit Successful", desc: "Your funds have been added to your balance." };
      case PaymentStatus.Failed:
        return { title: "Deposit Failed", desc: "There was an issue processing your payment." };
      case PaymentStatus.Cancelled:
        return { title: "Deposit Cancelled", desc: "The transaction was cancelled." };
      default:
        return { title: "Processing Deposit", desc: "We are waiting for confirmation from the provider." };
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
          <div className="mb-6">
            {getStatusIcon()}
          </div>
          <h1 className="text-2xl font-bold text-white mb-2">{title}</h1>
          <p className="text-[var(--mg-text-muted)] text-sm mb-6">{desc}</p>
          
          <div className="w-full bg-black/20 border border-white/5 rounded-xl p-4 text-left mb-6 space-y-3">
            <div className="flex justify-between items-center text-sm border-b border-white/5 pb-3">
              <span className="text-[var(--mg-text-muted)] font-medium">Transaction ID</span>
              <span className="text-white font-mono text-xs truncate max-w-[150px]" title={transaction.transactionId}>{transaction.transactionId}</span>
            </div>
            <div className="flex justify-between items-center text-sm border-b border-white/5 pb-3">
              <span className="text-[var(--mg-text-muted)] font-medium">Amount</span>
              <span className="text-white font-mono font-bold">
                {new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(transaction.amount)}
              </span>
            </div>
            <div className="flex justify-between items-center text-sm border-b border-white/5 pb-3">
              <span className="text-[var(--mg-text-muted)] font-medium">Method</span>
              <span className="text-white capitalize">{transaction.provider}</span>
            </div>
            <div className="flex justify-between items-center text-sm">
              <span className="text-[var(--mg-text-muted)] font-medium">Date</span>
              <span className="text-white">
                {new Date(transaction.initiatedAt).toLocaleDateString()}
              </span>
            </div>
          </div>

          <div className="flex flex-col gap-3 w-full">
            <Link
              href="/dashboard"
              className="mg-btn-primary w-full py-3 text-sm flex items-center justify-center gap-2"
            >
              Return to Dashboard
              <ChevronRight className="w-4 h-4" />
            </Link>
            {transaction.status !== PaymentStatus.Completed && (
              <Link href={"/deposit" as any} className="text-xs text-[var(--mg-text-muted)] hover:text-white transition-colors py-2">
                Start a New Deposit
              </Link>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
