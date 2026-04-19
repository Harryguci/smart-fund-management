import { PageHeader } from "@/components/layout/page-header";
import { getTranslations } from "next-intl/server";

export default async function AdminInvestorAccountsPage() {
  const t = await getTranslations("AdminInvestorAccounts");

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />

      <div className="mg-card">
        <div className="text-sm text-[var(--mg-text-secondary)]">{t("notImplemented")}</div>
      </div>
    </div>
  );
}
