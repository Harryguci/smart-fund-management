"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useAddBankAccount } from "@/features/investor/queries/use-investor-queries";
import { X } from "lucide-react";
import { useTranslations } from "next-intl";

type AddBankAccountValues = {
  bankName: string;
  accountNumber: string;
  accountHolderName: string;
  branch?: string;
  swiftCode?: string;
};

export function AddBankAccountModal({
  isOpen,
  onClose,
  investorId,
}: {
  isOpen: boolean;
  onClose: () => void;
  investorId: string;
}) {
  const t = useTranslations("BankAccounts");
  const tc = useTranslations("Common");
  const addMutation = useAddBankAccount();
  const addBankAccountSchema = z.object({
    bankName: z.string().min(2, t("validation.bankName")),
    accountNumber: z.string().min(5, t("validation.accountNumber")),
    accountHolderName: z.string().min(2, t("validation.accountHolderName")),
    branch: z.string().optional(),
    swiftCode: z.string().optional(),
  });

  const form = useForm<AddBankAccountValues>({
    resolver: zodResolver(addBankAccountSchema),
    defaultValues: {
      bankName: "",
      accountNumber: "",
      accountHolderName: "",
      branch: "",
      swiftCode: "",
    },
  });

  if (!isOpen) return null;

  const onSubmit = (values: AddBankAccountValues) => {
    addMutation.mutate(
      { investorId, data: values },
      {
        onSuccess: () => {
          form.reset();
          onClose();
        },
      }
    );
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto mg-overlay-scrim p-4">
      <div className="relative w-full max-w-md rounded-xl bg-white shadow-lg">
        <div className="flex items-center justify-between border-b px-6 py-4">
          <h2 className="text-lg font-semibold text-slate-800">{t("modalTitle")}</h2>
          <button
            onClick={onClose}
            className="rounded-md p-1 hover:bg-slate-100"
            aria-label={tc("close")}
          >
            <X size={20} className="text-slate-500" />
          </button>
        </div>

        <form onSubmit={form.handleSubmit(onSubmit)} className="p-6">
          <div className="space-y-4">
            <div>
              <label className="block text-sm font-medium text-slate-700">{t("bankName")}</label>
              <input
                {...form.register("bankName")}
                className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
                placeholder={t("bankNamePlaceholder")}
              />
              {form.formState.errors.bankName && (
                <p className="mt-1 text-xs text-rose-500">{form.formState.errors.bankName.message}</p>
              )}
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700">{t("accountNumber")}</label>
              <input
                {...form.register("accountNumber")}
                className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
              />
              {form.formState.errors.accountNumber && (
                <p className="mt-1 text-xs text-rose-500">{form.formState.errors.accountNumber.message}</p>
              )}
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700">{t("accountHolderName")}</label>
              <input
                {...form.register("accountHolderName")}
                className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
              />
              {form.formState.errors.accountHolderName && (
                <p className="mt-1 text-xs text-rose-500">{form.formState.errors.accountHolderName.message}</p>
              )}
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-slate-700">{t("branchOptional")}</label>
                <input
                  {...form.register("branch")}
                  className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-slate-700">{t("swiftCodeOptional")}</label>
                <input
                  {...form.register("swiftCode")}
                  className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
                />
              </div>
            </div>
          </div>

          <div className="mt-6 flex justify-end gap-3">
            <button
              type="button"
              onClick={onClose}
              disabled={addMutation.isPending}
              className="rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 shadow-sm hover:bg-slate-50"
            >
              {tc("cancel")}
            </button>
            <button
              type="submit"
              disabled={addMutation.isPending}
              className="inline-flex justify-center rounded-md border border-transparent bg-blue-600 px-4 py-2 text-sm font-medium text-[var(--mg-text-primary)] shadow-sm hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:ring-offset-2 disabled:opacity-50"
            >
              {addMutation.isPending ? t("adding") : t("addAccount")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
