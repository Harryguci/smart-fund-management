import { BankAccountsTable } from "@/features/investor/components/bank-accounts-table";
import { PageHeader } from "@/components/layout/page-header";
import { getTranslations } from "next-intl/server";

export default async function BankAccountsPage() {
  const t = await getTranslations("BankAccounts");

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />
      <BankAccountsTable />
    </div>
  );
}
