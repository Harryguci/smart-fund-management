"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Controller, useForm } from "react-hook-form";
import { MoneyInput } from "@/components/money-input";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { useInitiateDeposit } from "@/features/payment/queries/use-payment-queries";
import {
  PaymentProviderType,
  PaymentMethod,
  PaymentInitializationResponse,
  PayOsProviderData,
  DepositFlow,
} from "@/lib/api/payment-types";
import { AlertCircle, QrCode, CreditCard, ArrowRight } from "lucide-react";
import { randomId } from "@/lib/random-id";

type DepositValues = {
  amount: number;
  depositFlow: "vietqr" | "checkout";
};

function isPayOsProviderData(data: unknown): data is PayOsProviderData {
  if (!data || typeof data !== "object") return false;
  const record = data as Record<string, unknown>;
  return typeof record.transferContent === "string" && typeof record.amount === "number";
}

function buildQrImageUrl(providerData: PayOsProviderData, amount: number): string | null {
  if (providerData.qrCode?.startsWith("http")) {
    return providerData.qrCode;
  }

  if (providerData.bankId && providerData.accountNumber) {
    const addInfo = encodeURIComponent(providerData.transferContent);
    const accountName = encodeURIComponent(providerData.accountName ?? "SmartFund");
    return `https://img.vietqr.io/image/${providerData.bankId}-${providerData.accountNumber}-print.png?amount=${amount}&addInfo=${addInfo}&accountName=${accountName}`;
  }

  return providerData.qrCode ?? null;
}

export function DepositForm() {
  const t = useTranslations("DepositForm");
  const tc = useTranslations("Common");
  const router = useRouter();
  const { data: session } = useSession();
  const userId =
    session?.user?.id ||
    (session as { investorId?: string } | null)?.investorId;
  const initiateMutation = useInitiateDeposit();

  const [step, setStep] = useState<"FORM" | "QR_CODE">("FORM");
  const [depositData, setDepositData] = useState<{
    amount: number;
    response: PaymentInitializationResponse;
  } | null>(null);
  const depositSchema = z.object({
    amount: z.number().min(10000, t("validation.minAmount")),
    depositFlow: z.enum(["vietqr", "checkout"]),
  });

  const form = useForm<DepositValues>({
    resolver: zodResolver(depositSchema),
    defaultValues: {
      amount: 100000,
      depositFlow: "vietqr",
    },
  });

  const onSubmit = (values: DepositValues) => {
    if (!userId) return;

    const depositFlow = values.depositFlow as DepositFlow;
    const method =
      depositFlow === "vietqr" ? PaymentMethod.BankTransfer : PaymentMethod.EWallet;

    initiateMutation.mutate(
      {
        investorId: userId,
        amount: values.amount,
        currency: "VND",
        method,
        provider: PaymentProviderType.PayOS,
        depositFlow,
        idempotencyKey: randomId(),
      },
      {
        onSuccess: (data) => {
          if (!data.isSuccess || !data.transactionId) return;

          if (depositFlow === "checkout" && data.checkoutUrl) {
            window.location.href = data.checkoutUrl;
            return;
          }

          if (depositFlow === "vietqr") {
            setDepositData({ amount: values.amount, response: data });
            setStep("QR_CODE");
            return;
          }

          router.push(`/deposit/${data.transactionId}`);
        },
      }
    );
  };

  if (step === "QR_CODE" && depositData) {
    const { amount, response } = depositData;
    const providerData = isPayOsProviderData(response.providerData)
      ? response.providerData
      : null;

    if (!providerData) {
      return (
        <ErrorCard
          message={t("paymentDetailsUnavailable")}
          onBack={() => setStep("FORM")}
        />
      );
    }

    const qrUrl = buildQrImageUrl(providerData, amount);
    if (!qrUrl) {
      return (
        <ErrorCard
          message={t("qrUnavailable")}
          onBack={() => setStep("FORM")}
        />
      );
    }

    return (
      <div className="mg-card max-w-md w-full mx-auto">
        <QrStep
          amount={amount}
          qrUrl={qrUrl}
          transferContent={providerData.transferContent}
          bankName={providerData.bankName ?? "—"}
          accountNumber={providerData.accountNumber ?? "—"}
          onTrack={() => router.push(`/deposit/${response.transactionId}`)}
        />
      </div>
    );
  }

  const selectedFlow = form.watch("depositFlow");

  return (
    <div className="mg-card max-w-xl w-full mx-auto">
      <FormHeader />
      <FormAlerts initiateMutation={initiateMutation} />
      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-8 p-6 pt-4">
        <AmountField form={form} />
        <MethodField form={form} selectedFlow={selectedFlow} />
        <button
          type="submit"
          disabled={initiateMutation.isPending}
          className="mg-btn-primary w-full py-3.5 text-sm flex items-center justify-center gap-2"
        >
          {initiateMutation.isPending ? t("processing") : t("proceed")}
          {!initiateMutation.isPending && <ArrowRight className="w-4 h-4" />}
        </button>
      </form>
    </div>
  );
}

function FormHeader() {
  const t = useTranslations("DepositForm");
  return (
    <div className="flex items-center gap-3 p-6 pb-0">
      <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)]">
        <QrCode className="w-5 h-5" />
      </div>
      <div>
        <h3 className="text-xl font-bold text-[var(--mg-text-primary)]">{t("title")}</h3>
        <p className="text-xs text-[var(--mg-text-muted)] mt-1 uppercase tracking-wider font-bold">
          {t("subtitle")}
        </p>
      </div>
    </div>
  );
}

function FormAlerts({ initiateMutation }: { initiateMutation: ReturnType<typeof useInitiateDeposit> }) {
  const t = useTranslations("DepositForm");
  if (initiateMutation.isError) {
    return (
      <div className="mx-6 mb-4 rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-xs font-bold text-rose-300 flex gap-2">
        <AlertCircle className="w-4 h-4 shrink-0" />
        {initiateMutation.error instanceof Error
          ? initiateMutation.error.message
          : t("genericError")}
      </div>
    );
  }

  if (initiateMutation.isSuccess && !initiateMutation.data?.isSuccess) {
    return <InitErrorBanner message={initiateMutation.data?.errorMessage} />;
  }

  return null;
}

function ErrorCard({ message, onBack }: { message: string; onBack: () => void }) {
  const tc = useTranslations("Common");
  return (
    <div className="mg-card max-w-md w-full mx-auto p-6 text-center">
      <AlertCircle className="w-10 h-10 text-rose-400 mx-auto mb-4" />
      <p className="text-sm text-rose-300 mb-4">{message}</p>
      <button type="button" onClick={onBack} className="mg-btn-secondary w-full py-3 text-sm font-bold">
        {tc("back")}
      </button>
    </div>
  );
}

function InitErrorBanner({ message }: { message?: string | null }) {
  const t = useTranslations("DepositForm");
  return (
    <div className="mx-6 mb-4 rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-xs font-bold text-rose-300 flex gap-2">
      <AlertCircle className="w-4 h-4 shrink-0" />
      {message || t("initializationFailed")}
    </div>
  );
}

function QrStep({
  amount,
  qrUrl,
  transferContent,
  bankName,
  accountNumber,
  onTrack,
}: {
  amount: number;
  qrUrl: string;
  transferContent: string;
  bankName: string;
  accountNumber: string;
  onTrack: () => void;
}) {
  const t = useTranslations("DepositForm");
  return (
    <div className="flex flex-col items-center text-center space-y-6 p-6">
      <div className="w-16 h-16 rounded-2xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)]">
        <QrCode className="w-8 h-8" />
      </div>
      <div>
        <h3 className="mg-heading-lg">{t("scanTitle")}</h3>
        <p className="text-sm text-[var(--mg-text-muted)] mt-2">
          {t("scanBody")}
        </p>
      </div>
      <div className="bg-white p-4 rounded-xl">
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src={qrUrl} alt={t("qrAlt")} className="w-64 h-64 object-contain" />
      </div>
      <QrDetails
        amount={amount}
        bankName={bankName}
        accountNumber={accountNumber}
        transferContent={transferContent}
      />
      <button type="button" onClick={onTrack} className="mg-btn-secondary w-full py-3 text-sm font-bold">
        {t("track")}
      </button>
    </div>
  );
}

function QrDetails({
  amount,
  bankName,
  accountNumber,
  transferContent,
}: {
  amount: number;
  bankName: string;
  accountNumber: string;
  transferContent: string;
}) {
  const t = useTranslations("DepositForm");
  return (
    <div className="w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] rounded-xl p-4 text-left space-y-2 text-sm">
      <DetailRow
        label={t("detailAmount")}
        value={new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(amount)}
        accent
      />
      <DetailRow label={t("detailBank")} value={bankName} />
      <DetailRow label={t("detailAccount")} value={accountNumber} mono />
      <DetailRow label={t("detailTransferNote")} value={transferContent} badge />
    </div>
  );
}

function DetailRow({
  label,
  value,
  accent,
  mono,
  badge,
}: {
  label: string;
  value: string;
  accent?: boolean;
  mono?: boolean;
  badge?: boolean;
}) {
  return (
    <div className="flex justify-between items-center gap-2">
      <span className="text-xs text-[var(--mg-text-muted)] uppercase font-bold">{label}</span>
      {badge ? (
        <span className="text-[var(--mg-text-primary)] text-xs bg-[var(--mg-border)] px-2 py-1 rounded">{value}</span>
      ) : (
        <span
          className={`${accent ? "text-[var(--mg-accent-start)] font-bold font-mono" : "text-[var(--mg-text-primary)]"} ${mono ? "font-mono" : ""}`}
        >
          {value}
        </span>
      )}
    </div>
  );
}

function AmountField({ form }: { form: ReturnType<typeof useForm<DepositValues>> }) {
  const t = useTranslations("DepositForm");
  return (
    <div className="space-y-3">
      <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">
        {t("amountLabel")}
      </label>
      <div className="relative">
        <span className="absolute left-4 top-1/2 -translate-y-1/2 text-[var(--mg-text-muted)] font-bold">₫</span>
        <Controller
          name="amount"
          control={form.control}
          render={({ field }) => (
            <MoneyInput
              value={field.value}
              onChange={(raw) => field.onChange(raw === "" ? 0 : Number(raw))}
              allowDecimals={false}
              className="h-14 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl pl-10 pr-4 text-lg font-mono text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
            />
          )}
        />
      </div>
      {form.formState.errors.amount && (
        <p className="text-[10px] font-bold text-rose-400 pl-1">{form.formState.errors.amount.message}</p>
      )}
    </div>
  );
}

function MethodField({
  form,
  selectedFlow,
}: {
  form: ReturnType<typeof useForm<DepositValues>>;
  selectedFlow: string;
}) {
  const t = useTranslations("DepositForm");
  return (
    <div className="space-y-3">
      <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">
        {t("paymentMethod")}
      </label>
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <MethodCard
          value="vietqr"
          selected={selectedFlow === "vietqr"}
          title={t("methodVietQrTitle")}
          subtitle={t("methodVietQrSubtitle")}
          icon={<QrCode className="w-5 h-5" />}
          color="emerald"
          register={form.register}
        />
        <MethodCard
          value="checkout"
          selected={selectedFlow === "checkout"}
          title={t("methodCheckoutTitle")}
          subtitle={t("methodCheckoutSubtitle")}
          icon={<CreditCard className="w-5 h-5" />}
          color="accent"
          register={form.register}
        />
      </div>
    </div>
  );
}

function MethodCard({
  value,
  selected,
  title,
  subtitle,
  icon,
  color,
  register,
}: {
  value: DepositFlow;
  selected: boolean;
  title: string;
  subtitle: string;
  icon: React.ReactNode;
  color: "emerald" | "accent";
  register: ReturnType<typeof useForm<DepositValues>>["register"];
}) {
  const border =
    color === "emerald"
      ? selected
        ? "border-emerald-500 bg-emerald-500/10"
        : "border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)]"
      : selected
        ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/10"
        : "border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)]";

  const iconBg =
    color === "emerald"
      ? selected
        ? "bg-emerald-500/20 text-emerald-500"
        : "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)]"
      : selected
        ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]"
        : "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)]";

  return (
    <label className={`flex items-center p-4 rounded-xl border cursor-pointer transition-all ${border}`}>
      <input type="radio" value={value} {...register("depositFlow")} className="hidden" />
      <div className={`p-2 rounded-lg ${iconBg}`}>{icon}</div>
      <div className="ml-3 text-left">
        <p className="text-sm font-bold text-[var(--mg-text-primary)]">{title}</p>
        <p className="text-xs text-[var(--mg-text-muted)]">{subtitle}</p>
      </div>
    </label>
  );
}
