"use client";

import Link from "next/link";
import { AlertCircle } from "lucide-react";
import { useTranslations } from "next-intl";

export default function DepositCancelPage() {
  const t = useTranslations("DepositCancel");

  return (
    <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[70vh]">
      <div className="mg-card max-w-md w-full text-center p-8">
        <AlertCircle className="w-14 h-14 text-rose-500 mx-auto mb-4" />
        <h1 className="mg-heading-lg mb-2">{t("title")}</h1>
        <p className="text-sm text-[var(--mg-text-muted)] mb-6">{t("body")}</p>
        <Link href={"/deposit" as never} className="mg-btn-primary w-full py-3 text-sm">
          {t("retry")}
        </Link>
      </div>
    </div>
  );
}
