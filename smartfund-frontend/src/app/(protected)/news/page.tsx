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
        <h1 className="flex items-center gap-2 text-2xl font-bold tracking-tight text-slate-900">
          <Newspaper className="text-blue-600" />
          {t("investorPageTitle")}
        </h1>
        <p className="mt-1 text-sm text-slate-500">{t("investorPageSubtitle")}</p>
      </div>

      <NewsBrowser />
    </div>
  );
}
