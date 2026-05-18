"use client";

import { useSession } from "next-auth/react";
import {
  useInvestorProfile,
  useInvestorBankAccounts,
  useSetBankAccountDefault,
  useDeleteBankAccount,
} from "@/features/investor/queries/use-investor-queries";
import { useState } from "react";
import { BankAccountDto } from "@/lib/api/investor-types";
import { Plus, Check, Trash2, Building2 } from "lucide-react";
import { AddBankAccountModal } from "@/features/investor/components/add-bank-account-modal";
import { Modal } from "antd";
import { useTranslations } from "next-intl";

export function BankAccountsTable() {
  const t = useTranslations("BankAccounts");
  const tc = useTranslations("Common");
  const { data: session } = useSession();
  const userId = session?.user?.id;
  
  const { data: profile, isLoading: isLoadingProfile } = useInvestorProfile(userId);
  const investorId = profile?.id;

  const { data: bankAccounts, isLoading: isLoadingAccounts } = useInvestorBankAccounts(investorId);
  const setDefaultMutation = useSetBankAccountDefault();
  const deleteMutation = useDeleteBankAccount();
  const [modal, contextHolder] = Modal.useModal();

  const [isModalOpen, setIsModalOpen] = useState(false);

  if (isLoadingProfile || isLoadingAccounts) {
    return <p className="text-sm text-slate-600">{t("loadingAccounts")}</p>;
  }

  const handleSetDefault = (bankAccountId: string) => {
    if (!investorId) return;
    setDefaultMutation.mutate({ investorId, bankAccountId });
  };

  const handleDelete = (bankAccountId: string) => {
    if (!investorId) return;
    modal.confirm({
      title: t("deleteTitle"),
      content: t("deletePrompt"),
      centered: true,
      okText: tc("delete"),
      okButtonProps: { danger: true },
      onOk: () => {
        deleteMutation.mutate({ investorId, bankAccountId });
      },
    });
  };

  return (
    <div className="space-y-4">
      {contextHolder}
      <div className="flex items-center justify-between">
        <h3 className="text-lg font-semibold text-slate-800">{t("linkedAccounts")}</h3>
        <button
          onClick={() => setIsModalOpen(true)}
          className="inline-flex items-center gap-2 rounded-md bg-blue-600 px-4 py-2 text-sm font-medium text-[var(--mg-text-primary)] hover:bg-blue-700"
        >
          <Plus size={16} />
          {t("addAccount")}
        </button>
      </div>

      {(!bankAccounts || bankAccounts.length === 0) ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-slate-300 bg-slate-50 py-12">
          <Building2 className="mb-4 h-12 w-12 text-slate-400" />
          <h4 className="text-base font-medium text-slate-900">{t("emptyTitle")}</h4>
          <p className="mt-1 text-sm text-slate-500">
            {t("emptyBody")}
          </p>
        </div>
      ) : (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
          <table className="min-w-full divide-y divide-slate-200">
            <thead className="bg-slate-50">
              <tr>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">{t("bankDetails")}</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">{t("accountNumber")}</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">{t("status")}</th>
                <th className="px-6 py-3 text-right text-xs font-medium uppercase tracking-wider text-slate-500">{t("actions")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200 bg-white">
              {bankAccounts.map((account: BankAccountDto) => (
                <tr key={account.id}>
                  <td className="whitespace-nowrap px-6 py-4">
                    <div className="flex items-center">
                      <div>
                        <div className="font-medium text-slate-900 flex items-center gap-2">
                          {account.bankName}
                          {account.isDefault && (
                            <span className="inline-flex items-center rounded bg-blue-100 px-2 py-0.5 text-xs font-medium text-blue-800">
                              {t("primary")}
                            </span>
                          )}
                        </div>
                        <div className="text-sm text-slate-500">{account.accountHolderName}</div>
                      </div>
                    </div>
                  </td>
                  <td className="whitespace-nowrap px-6 py-4 text-sm text-slate-500">
                    ****{account.accountNumber.slice(-4)}
                  </td>
                  <td className="whitespace-nowrap px-6 py-4">
                    <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${
                      account.status === "Active" ? "bg-green-100 text-green-800" :
                      account.status === "Pending" ? "bg-yellow-100 text-yellow-800" :
                      "bg-rose-100 text-rose-800"
                    }`}>
                      {account.status}
                    </span>
                  </td>
                  <td className="whitespace-nowrap px-6 py-4 text-right text-sm font-medium">
                    <div className="flex justify-end gap-3">
                      {!account.isDefault && (
                        <button
                          onClick={() => handleSetDefault(account.id)}
                          disabled={setDefaultMutation.isPending || account.status !== "Active"}
                          className="text-blue-600 hover:text-blue-900 disabled:opacity-50 flex items-center gap-1"
                        >
                          <Check size={16} /> {t("setPrimary")}
                        </button>
                      )}
                      <button
                        onClick={() => handleDelete(account.id)}
                        disabled={deleteMutation.isPending || account.isDefault}
                        className="text-rose-600 hover:text-rose-900 disabled:opacity-50 flex items-center gap-1"
                      >
                        <Trash2 size={16} /> {tc("delete")}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {isModalOpen && investorId && (
        <AddBankAccountModal 
          isOpen={isModalOpen} 
          onClose={() => setIsModalOpen(false)} 
          investorId={investorId} 
        />
      )}
    </div>
  );
}
