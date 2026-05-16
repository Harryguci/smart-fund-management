"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { Clock, ChevronRight } from "lucide-react";
import { useTranslations } from "next-intl";

export default function DepositReturnPage() {
  const searchParams = useSearchParams();
  const t = useTranslations("DepositReturn");
  const transactionId = searchParams.get("transactionId");

  return (
    <div className="w-full h-full p-4 md:p-8 flex items-center justify-center min-h-[70vh]">
      <div className="mg-card max-w-md w-full text-center p-8">
        <Clock className="w-14 h-14 text-yellow-500 mx-auto mb-4" />
        <h1 className="mg-heading-lg mb-2">{t("title")}</h1>
        <p className="text-sm text-[var(--mg-text-muted)] mb-6">{t("body")}</p>
        {transactionId ? (
          <Link
            href={`/deposit/${transactionId}`}
            className="mg-btn-primary w-full py-3 text-sm flex items-center justify-center gap-2"
          >
            {t("track")}
            <ChevronRight className="w-4 h-4" />
          </Link>
        ) : (
          <Link href={"/deposit" as never} className="mg-btn-secondary w-full py-3 text-sm">
            {t("back")}
          </Link>
        )}
      </div>
    </div>
  );
}
