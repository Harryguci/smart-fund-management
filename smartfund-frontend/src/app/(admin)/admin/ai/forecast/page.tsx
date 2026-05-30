"use client";

import { useTranslations } from "next-intl";
import { RecommendationSettingsPanel } from "@/features/admin-ops/components/recommendation-settings-panel";

export default function AdminAiForecastPage() {
  const t = useTranslations("AdminAiForecast");

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="mg-heading-lg tracking-tight">{t("title")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <RecommendationSettingsPanel />
    </section>
  );
}
