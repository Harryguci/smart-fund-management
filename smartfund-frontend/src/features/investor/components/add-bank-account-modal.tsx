"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useAddBankAccount } from "@/features/investor/queries/use-investor-queries";
import { X } from "lucide-react";

const addBankAccountSchema = z.object({
  bankName: z.string().min(2, "Bank Name is required"),
  accountNumber: z.string().min(5, "Account Number is required"),
  accountHolderName: z.string().min(2, "Account Holder Name is required"),
  branch: z.string().optional(),
  swiftCode: z.string().optional(),
});

type AddBankAccountValues = z.infer<typeof addBankAccountSchema>;

export function AddBankAccountModal({
  isOpen,
  onClose,
  investorId,
}: {
  isOpen: boolean;
  onClose: () => void;
  investorId: string;
}) {
  const addMutation = useAddBankAccount();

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
          <h2 className="text-lg font-semibold text-slate-800">Add Bank Account</h2>
          <button
            onClick={onClose}
            className="rounded-md p-1 hover:bg-slate-100"
          >
            <X size={20} className="text-slate-500" />
          </button>
        </div>

        <form onSubmit={form.handleSubmit(onSubmit)} className="p-6">
          <div className="space-y-4">
            <div>
              <label className="block text-sm font-medium text-slate-700">Bank Name</label>
              <input
                {...form.register("bankName")}
                className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
                placeholder="e.g. Chase Bank"
              />
              {form.formState.errors.bankName && (
                <p className="mt-1 text-xs text-rose-500">{form.formState.errors.bankName.message}</p>
              )}
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700">Account Number</label>
              <input
                {...form.register("accountNumber")}
                className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
              />
              {form.formState.errors.accountNumber && (
                <p className="mt-1 text-xs text-rose-500">{form.formState.errors.accountNumber.message}</p>
              )}
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700">Account Holder Name</label>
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
                <label className="block text-sm font-medium text-slate-700">Branch (Optional)</label>
                <input
                  {...form.register("branch")}
                  className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-slate-700">SWIFT Code (Optional)</label>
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
              Cancel
            </button>
            <button
              type="submit"
              disabled={addMutation.isPending}
              className="inline-flex justify-center rounded-md border border-transparent bg-blue-600 px-4 py-2 text-sm font-medium text-[var(--mg-text-primary)] shadow-sm hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:ring-offset-2 disabled:opacity-50"
            >
              {addMutation.isPending ? "Adding..." : "Add Account"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
