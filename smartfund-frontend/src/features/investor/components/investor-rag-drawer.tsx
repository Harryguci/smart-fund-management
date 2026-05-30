"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { InvestorRagShell } from "@/features/investor/components/investor-rag-shell";

type InvestorRagDrawerProps = {
  open: boolean;
  onClose: () => void;
};

export function InvestorRagDrawer({ open, onClose }: InvestorRagDrawerProps) {
  const t = useTranslations("InvestorRag");

  React.useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open, onClose]);

  if (!open) return null;

  return (
    <div className="fixed inset-0 z-50 flex justify-end">
      <button
        type="button"
        className="absolute inset-0 mg-overlay-scrim"
        aria-label={t("close")}
        onClick={onClose}
      />
      <aside
        className="relative flex h-full w-full max-w-2xl flex-col border-l border-[var(--mg-border)] bg-[var(--mg-surface)] shadow-2xl"
        role="dialog"
        aria-modal="true"
        aria-labelledby="investor-rag-title"
      >
        <div id="investor-rag-title" className="sr-only">
          {t("drawerTitle")}
        </div>
        <InvestorRagShell variant="drawer" onClose={onClose} />
      </aside>
    </div>
  );
}
