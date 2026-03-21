"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useSession } from "next-auth/react";
import { useInitiateDeposit } from "@/features/payment/queries/use-payment-queries";
import { PaymentProviderType, PaymentMethod, PaymentInitializationResponse, BankTransferProviderData } from "@/lib/api/payment-types";
import { AlertCircle, QrCode, CreditCard, Building, Banknote, ArrowRight } from "lucide-react";

const depositSchema = z.object({
  amount: z.number().min(10000, "Minimum deposit is 10,000 VND"),
  provider: z.nativeEnum(PaymentProviderType, {
    message: "Please select a payment method",
  }),
});

type DepositValues = z.infer<typeof depositSchema>;

function isBankTransferProviderData(data: unknown): data is BankTransferProviderData {
  if (!data || typeof data !== "object") return false;
  const record = data as Record<string, unknown>;
  return (
    typeof record.bankId === "string" &&
    typeof record.bankName === "string" &&
    typeof record.accountName === "string" &&
    typeof record.accountNumber === "string" &&
    typeof record.transferContent === "string"
  );
}

export function DepositForm() {
  const router = useRouter();
  const { data: session } = useSession();
  const userId =
    session?.user?.id ||
    (session as { investorId?: string } | null)?.investorId; // fallback logic
  const initiateMutation = useInitiateDeposit();

  const [step, setStep] = useState<"FORM" | "QR_CODE">("FORM");
  const [depositData, setDepositData] = useState<{ amount: number; response: PaymentInitializationResponse } | null>(null);

  const form = useForm<DepositValues>({
    resolver: zodResolver(depositSchema),
    defaultValues: {
      amount: 100000,
      provider: PaymentProviderType.VNPay,
    },
  });

  const onSubmit = (values: DepositValues) => {
    if (!userId) {
      console.error("Missing User ID");
      return;
    }

    const method =
      values.provider === PaymentProviderType.ManualBankTransfer
        ? PaymentMethod.BankTransfer
        : PaymentMethod.EWallet;

    initiateMutation.mutate(
      {
        investorId: userId,
        amount: values.amount,
        currency: "VND",
        method,
        provider: values.provider,
        idempotencyKey: crypto.randomUUID(),
      },
      {
        onSuccess: (data) => {
          if (!data.isSuccess) {
            return;
          }

          const transactionId = data.transactionId;
          if (!transactionId) {
            return;
          }

          if (data.checkoutUrl) {
            window.location.href = data.checkoutUrl;
          } else {
            setDepositData({ amount: values.amount, response: data });
            setStep("QR_CODE");
          }
        },
      }
    );
  };

  if (step === "QR_CODE" && depositData) {
    const { amount, response } = depositData;
    const providerData = isBankTransferProviderData(response.providerData) ? response.providerData : null;
    const bankId = providerData?.bankId ?? "bidv";
    const bankName = providerData?.bankName ?? "BIDV";
    const accountNumber = providerData?.accountNumber ?? "1234567890";
    const accountName = encodeURIComponent(providerData?.accountName ?? "SMARTFUND GLOBAL");
    const transferContent = providerData?.transferContent ?? response.externalReferenceId ?? "SmartFund";
    const addInfo = encodeURIComponent(transferContent);
    // vietqr endpoint
    const qrUrl = `https://img.vietqr.io/image/${bankId}-${accountNumber}-print.png?amount=${amount}&addInfo=${addInfo}&accountName=${accountName}`;

    return (
      <div className="mg-card max-w-md w-full mx-auto relative overflow-hidden group">
        <div className="absolute top-0 right-0 w-32 h-32 bg-[var(--mg-accent-start)]/10 blur-[50px] rounded-full pointer-events-none" />
        <div className="absolute bottom-0 left-0 w-32 h-32 bg-[var(--mg-accent-end)]/10 blur-[50px] rounded-full pointer-events-none" />
        
        <div className="relative z-10 flex flex-col items-center text-center space-y-6">
          <div className="w-16 h-16 rounded-2xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex flex-col items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_20px_rgba(var(--mg-accent-glow),0.2)]">
            <QrCode className="w-8 h-8" />
          </div>

          <div>
            <h3 className="text-2xl font-bold text-white tracking-tight">Transfer Funds</h3>
            <p className="text-sm text-[var(--mg-text-muted)] mt-2">
              Scan this QR code using your banking application to complete the deposit.
            </p>
          </div>

          <div className="bg-white p-4 rounded-xl shadow-lg border-4 border-white/10 dark:border-white/5">
            {/* eslint-disable-next-line @next/next/no-img-element */}
            <img src={qrUrl} alt="Bank QR Code" className="w-64 h-64 object-contain" />
          </div>

          <div className="w-full space-y-3 mt-4 text-left">
            <div className="bg-black/30 border border-white/5 rounded-xl p-4">
              <div className="flex justify-between items-center mb-2">
                <span className="text-xs text-[var(--mg-text-muted)] uppercase tracking-wider font-bold">Amount</span>
                <span className="text-[var(--mg-accent-start)] font-mono font-bold">{new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(amount)}</span>
              </div>
              <div className="flex justify-between items-center mb-2">
                <span className="text-xs text-[var(--mg-text-muted)] uppercase tracking-wider font-bold">Bank Name</span>
                <span className="text-white font-medium text-sm">{bankName}</span>
              </div>
              <div className="flex justify-between items-center mb-2">
                <span className="text-xs text-[var(--mg-text-muted)] uppercase tracking-wider font-bold">Account No.</span>
                <span className="text-white font-mono font-medium text-sm">{accountNumber}</span>
              </div>
              <div className="flex justify-between items-center">
                <span className="text-xs text-[var(--mg-text-muted)] uppercase tracking-wider font-bold">Message</span>
                <span className="text-white font-medium text-xs bg-white/10 px-2 py-1 rounded">{transferContent}</span>
              </div>
            </div>
          </div>

          <button
            onClick={() => {
              if (depositData.response.transactionId) {
                router.push(`/deposit/${depositData.response.transactionId}`);
                return;
              }
              setStep("FORM");
            }}
            className="mg-btn-secondary w-full py-3 text-sm font-bold mt-4"
          >
            Track Deposit Status
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="mg-card max-w-xl w-full mx-auto relative group">
      <div className="flex items-center gap-3 mb-8">
        <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex flex-col items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
          <Banknote className="w-5 h-5" />
        </div>
        <div>
          <h3 className="text-xl font-bold text-white tracking-tight leading-none">
            Deposit Funds
          </h3>
          <p className="text-xs text-[var(--mg-text-muted)] mt-1.5 font-bold uppercase tracking-wider">
            Add balance to your investing account
          </p>
        </div>
      </div>

      {initiateMutation.isError && (
        <div className="mb-6 rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-xs font-bold text-rose-300 flex items-center gap-2 animate-in fade-in slide-in-from-top-2">
          <AlertCircle className="w-4 h-4" />
          Failed to initiate deposit.{" "}
          {initiateMutation.error instanceof Error
            ? initiateMutation.error.message
            : "Please try again."}
        </div>
      )}

      {initiateMutation.isSuccess && !initiateMutation.data?.isSuccess && (
        <div className="mb-6 rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-xs font-bold text-rose-300 flex items-center gap-2 animate-in fade-in slide-in-from-top-2">
          <AlertCircle className="w-4 h-4" />
          {initiateMutation.data?.errorMessage || "Initialization failed at provider."}
        </div>
      )}

      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-8">
        <div className="space-y-3">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
            Deposit Amount (VND)
          </label>
          <div className="relative">
            <span className="absolute left-4 top-1/2 -translate-y-1/2 font-bold text-white/40">₫</span>
            <input
              {...form.register("amount", { valueAsNumber: true })}
              type="number"
              placeholder="100000"
              className="h-14 w-full bg-black/20 border border-white/10 rounded-xl pl-10 pr-4 text-lg font-mono text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner"
            />
          </div>
          {form.formState.errors.amount && (
            <p className="mt-1.5 text-[10px] font-bold text-rose-400 pl-1">
              {form.formState.errors.amount.message}
            </p>
          )}
        </div>

        <div className="space-y-3">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
            Recharge Method
          </label>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            
            {/* VNPay Option */}
            <label className={`relative flex items-center p-4 rounded-xl border transition-all cursor-pointer ${form.watch("provider") === PaymentProviderType.VNPay ? "bg-[var(--mg-accent-start)]/10 border-[var(--mg-accent-start)] shadow-[0_0_15px_rgba(var(--mg-accent-glow),0.1)]" : "bg-black/20 border-white/5 hover:bg-white/5 hover:border-white/10"}`}>
              <input
                type="radio"
                value={PaymentProviderType.VNPay}
                {...form.register("provider")}
                className="hidden"
              />
              <div className="flex items-center gap-3">
                <div className={`p-2 rounded-lg ${form.watch("provider") === PaymentProviderType.VNPay ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]" : "bg-white/5 text-white/50"}`}>
                  <CreditCard className="w-5 h-5" />
                </div>
                <div>
                  <p className="text-sm font-bold text-white">VNPay Gateway</p>
                  <p className="text-xs text-[var(--mg-text-muted)] mt-0.5">ATM / Credit Card</p>
                </div>
              </div>
            </label>

            {/* Momo Option */}
            <label className={`relative flex items-center p-4 rounded-xl border transition-all cursor-pointer ${form.watch("provider") === PaymentProviderType.Momo ? "bg-pink-500/10 border-pink-500 shadow-[0_0_15px_rgba(236,72,153,0.1)]" : "bg-black/20 border-white/5 hover:bg-white/5 hover:border-white/10"}`}>
              <input
                type="radio"
                value={PaymentProviderType.Momo}
                {...form.register("provider")}
                className="hidden"
              />
              <div className="flex items-center gap-3">
                <div className={`p-2 rounded-lg ${form.watch("provider") === PaymentProviderType.Momo ? "bg-pink-500/20 text-pink-500" : "bg-white/5 text-white/50"}`}>
                  <CreditCard className="w-5 h-5" />
                </div>
                <div>
                  <p className="text-sm font-bold text-white">MoMo eWallet</p>
                  <p className="text-xs text-[var(--mg-text-muted)] mt-0.5">Quick scan</p>
                </div>
              </div>
            </label>

            {/* Manual Bank Transfer Option */}
            <label className={`relative flex items-center p-4 rounded-xl border transition-all cursor-pointer md:col-span-2 ${form.watch("provider") === PaymentProviderType.ManualBankTransfer ? "bg-emerald-500/10 border-emerald-500 shadow-[0_0_15px_rgba(16,185,129,0.1)]" : "bg-black/20 border-white/5 hover:bg-white/5 hover:border-white/10"}`}>
              <input
                type="radio"
                value={PaymentProviderType.ManualBankTransfer}
                {...form.register("provider")}
                className="hidden"
              />
              <div className="flex items-center gap-3">
                <div className={`p-2 rounded-lg ${form.watch("provider") === PaymentProviderType.ManualBankTransfer ? "bg-emerald-500/20 text-emerald-500" : "bg-white/5 text-white/50"}`}>
                  <Building className="w-5 h-5" />
                </div>
                <div>
                  <p className="text-sm font-bold text-white">Bank Transfer (VietQR)</p>
                  <p className="text-xs text-[var(--mg-text-muted)] mt-0.5">Scan via your mobile banking app seamlessly.</p>
                </div>
              </div>
            </label>
          </div>
          {form.formState.errors.provider && (
            <p className="mt-1.5 text-[10px] font-bold text-rose-400 pl-1">
              {form.formState.errors.provider.message}
            </p>
          )}
        </div>

        <div className="flex justify-end pt-4">
          <button
            type="submit"
            disabled={initiateMutation.isPending}
            className="mg-btn-primary py-3.5 px-8 text-sm flex items-center gap-2 group shadow-[0_8px_20px_var(--mg-accent-glow)] transition-all hover:scale-[1.02] w-full justify-center"
          >
            {initiateMutation.isPending ? "Processing..." : "Proceed to Payment"}
            {!initiateMutation.isPending && (
              <ArrowRight className="w-4 h-4 transition-transform group-hover:translate-x-1" />
            )}
          </button>
        </div>
      </form>
    </div>
  );
}
