"use client";

import { useTranslations } from "next-intl";

export default function ProtectedError({
  error,
  reset,
}: {
  error: Error;
  reset: () => void;
}) {
  const t = useTranslations("ProtectedRoute");

  return (
    <div className="rounded border border-rose-200 bg-rose-50 p-4 text-rose-900">
      <p className="font-medium">{t("error")}</p>
      <p className="mt-2 text-sm">{error.message}</p>
      <button
        type="button"
        onClick={() => reset()}
        className="mt-3 rounded bg-rose-900 px-3 py-1 text-sm text-[var(--mg-text-primary)]"
      >
        {t("tryAgain")}
      </button>
    </div>
  );
}
