import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/layout/page-header";
import { InvestorRagShell } from "@/features/investor/components/investor-rag-shell";

export default async function InvestorAssistantPage() {
  const t = await getTranslations("InvestorRag");

  return (
    <section className="space-y-6">
      <PageHeader title={t("pageTitle")} description={t("pageSubtitle")} />
      <InvestorRagShell variant="page" />
    </section>
  );
}
