"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { X, Sparkles } from "lucide-react";
import { InvestorRagChat } from "@/features/investor/components/investor-rag-chat";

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
        className="relative flex h-full w-full max-w-lg flex-col border-l border-[var(--mg-border)] bg-[var(--mg-surface)] shadow-2xl"
        role="dialog"
        aria-modal="true"
        aria-labelledby="investor-rag-title"
      >
        <header className="flex items-center gap-3 border-b border-[var(--mg-border)] px-4 py-4 shrink-0">
          <div className="flex h-10 w-10 items-center justify-center rounded-2xl bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]">
            <Sparkles className="h-5 w-5" />
          </div>
          <div className="min-w-0 flex-1">
            <h2 id="investor-rag-title" className="text-sm font-semibold text-[var(--mg-text-primary)]">
              {t("drawerTitle")}
            </h2>
            <p className="text-xs text-[var(--mg-text-muted)]">{t("drawerSubtitle")}</p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-2 text-[var(--mg-text-muted)] hover:bg-[var(--mg-surface-hover)] hover:text-[var(--mg-text-primary)]"
            aria-label={t("close")}
          >
            <X className="h-5 w-5" />
          </button>
        </header>
        <div className="flex-1 min-h-0">
          <InvestorRagChat onClose={onClose} />
        </div>
      </aside>
    </div>
  );
}
