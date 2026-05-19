import { getTranslations } from "next-intl/server";
import { NewsBrowser } from "@/components/news/NewsBrowser";
import { Newspaper } from "lucide-react";

export async function generateMetadata() {
  const t = await getTranslations("News");
  return { title: t("investorPageTitle") };
}

export default async function InvestorNewsPage() {
  const t = await getTranslations("News");

  return (
    <div className="space-y-6">
      <div>
        <h1 className="flex items-center gap-2 text-[22px] font-bold tracking-tight text-[var(--mg-text-primary)]">
          <Newspaper className="text-[var(--mg-accent-start)]" />
          {t("investorPageTitle")}
        </h1>
        <p className="mt-1.5 text-[13px] text-[var(--mg-text-secondary)]">{t("investorPageSubtitle")}</p>
      </div>

      <NewsBrowser />
    </div>
  );
}
