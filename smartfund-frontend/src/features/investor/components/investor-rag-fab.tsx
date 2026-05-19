"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { MessageCircle } from "lucide-react";
import { InvestorRagDrawer } from "@/features/investor/components/investor-rag-drawer";

export function InvestorRagFab() {
  const t = useTranslations("InvestorRag");
  const [open, setOpen] = React.useState(false);

  return (
    <>
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="fixed bottom-6 right-6 z-40 flex h-14 w-14 items-center justify-center rounded-full bg-gradient-to-br from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] text-white shadow-lg shadow-[var(--mg-accent-start)]/30 transition-transform hover:scale-105 focus:outline-none focus-visible:ring-2 focus-visible:ring-[var(--mg-accent-start)] focus-visible:ring-offset-2 focus-visible:ring-offset-[var(--mg-bg)]"
        aria-label={t("fabLabel")}
        title={t("fabLabel")}
      >
        <MessageCircle className="h-6 w-6" />
      </button>
      <InvestorRagDrawer open={open} onClose={() => setOpen(false)} />
    </>
  );
}
