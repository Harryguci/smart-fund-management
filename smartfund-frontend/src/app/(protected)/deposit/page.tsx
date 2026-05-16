"use client";

import { useTranslations } from "next-intl";
import { DepositForm } from "@/features/payment/components/deposit-form";

export default function DepositPage() {
  const t = useTranslations("Deposit");

  return (
    <div className="w-full h-full p-4 md:p-8 animate-in fade-in slide-in-from-bottom-4 duration-500">
      <div className="max-w-4xl mx-auto space-y-6">
        <div>
          <h1 className="text-3xl font-bold text-[var(--mg-text-primary)] tracking-tight font-heading">{t("title")}</h1>
          <p className="text-sm text-[var(--mg-text-muted)] mt-2">{t("description")}</p>
        </div>

        <div className="pt-4">
          <DepositForm />
        </div>
      </div>
    </div>
  );
}
