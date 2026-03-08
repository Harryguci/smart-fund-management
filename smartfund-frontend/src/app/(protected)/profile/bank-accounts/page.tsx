import { BankAccountsTable } from "@/features/investor/components/bank-accounts-table";
import { PageHeader } from "@/components/layout/page-header";

export default function BankAccountsPage() {
  return (
    <div className="space-y-6">
      <PageHeader
        title="Bank Accounts"
        description="Manage your linked bank accounts for subscriptions and redemptions."
      />
      <BankAccountsTable />
    </div>
  );
}
