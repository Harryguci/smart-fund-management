"use client";

import { useAdminInvestorDetail, useAdminInvestorStatusMutation, useAdminInvestorBankAccounts } from "@/features/admin/queries/use-admin-investors";
import { PageHeader } from "@/components/layout/page-header";
import { useParams, useRouter } from "next/navigation";
import { ArrowLeft, CheckCircle, XCircle, AlertTriangle } from "lucide-react";
import Link from "next/link";
import { BankAccountDto } from "@/lib/api/investor-types";

export default function AdminInvestorDetailPage() {
  const params = useParams();
  const id = params.id as string;
  const router = useRouter();

  const { data: investor, isLoading, error } = useAdminInvestorDetail(id);
  const { data: bankAccounts, isLoading: bankLoading } = useAdminInvestorBankAccounts(id);
  const statusMutation = useAdminInvestorStatusMutation();

  const handleStatusChange = (status: "activate" | "suspend" | "deactivate") => {
    if (!investor) return;
    const actionText = status === "activate" ? "Activate" : status === "suspend" ? "Suspend" : "Deactivate";
    if (confirm(`Are you sure you want to ${actionText} this user?`)) {
      statusMutation.mutate({ id: investor.id, action: status });
    }
  };

  if (isLoading) {
    return <p className="p-6 text-sm text-slate-600">Loading investor details...</p>;
  }

  if (error || !investor) {
    return (
      <div className="p-6">
        <div className="rounded border border-rose-200 bg-rose-50 p-4 text-rose-800">
          Failed to load investor details.
        </div>
        <button onClick={() => router.back()} className="mt-4 text-blue-600">
          &larr; Go Back
        </button>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <Link href={"/admin/investors" as any} className="inline-flex items-center text-sm font-medium text-slate-500 hover:text-slate-900">
        <ArrowLeft className="mr-2 h-4 w-4" />
        Back to Investors
      </Link>

      <PageHeader
        title={investor.fullName}
        description={`Investor ID: ${investor.id}`}
        action={
          <div className="flex gap-2">
            {investor.status !== "Active" && (
              <button
                onClick={() => handleStatusChange("activate")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-md bg-green-600 px-4 py-2 text-sm font-medium text-white hover:bg-green-700 disabled:opacity-50"
              >
                <CheckCircle size={16} /> Activate
              </button>
            )}
            {investor.status !== "Suspended" && (
              <button
                onClick={() => handleStatusChange("suspend")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-md bg-yellow-600 px-4 py-2 text-sm font-medium text-white hover:bg-yellow-700 disabled:opacity-50"
              >
                <AlertTriangle size={16} /> Suspend
              </button>
            )}
            {investor.status !== "Inactive" && investor.status !== "Pending" && (
              <button
                onClick={() => handleStatusChange("deactivate")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-md bg-rose-600 px-4 py-2 text-sm font-medium text-white hover:bg-rose-700 disabled:opacity-50"
              >
                <XCircle size={16} /> Deactivate
              </button>
            )}
          </div>
        }
      />

      <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
        <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
          <h3 className="mb-4 text-lg font-semibold text-slate-800">Profile Information</h3>
          <dl className="space-y-4 text-sm">
            <div className="grid grid-cols-3">
              <dt className="text-slate-500 font-medium">Status</dt>
              <dd className="col-span-2 font-semibold text-slate-900">{investor.status}</dd>
            </div>
            <div className="grid grid-cols-3">
              <dt className="text-slate-500 font-medium">Email</dt>
              <dd className="col-span-2 text-slate-900">{investor.email}</dd>
            </div>
            <div className="grid grid-cols-3">
              <dt className="text-slate-500 font-medium">Phone</dt>
              <dd className="col-span-2 text-slate-900">{investor.phone}</dd>
            </div>
            <div className="grid grid-cols-3">
              <dt className="text-slate-500 font-medium">Identity Number</dt>
              <dd className="col-span-2 text-slate-900">{investor.identityNumber}</dd>
            </div>
             <div className="grid grid-cols-3">
               <dt className="text-slate-500 font-medium">Date of Birth</dt>
               <dd className="col-span-2 text-slate-900">
                  {new Date(investor.dateOfBirth).toLocaleDateString()}
               </dd>
            </div>
             <div className="grid grid-cols-3">
               <dt className="text-slate-500 font-medium">Account Created</dt>
               <dd className="col-span-2 text-slate-900">
                  {new Date(investor.creationTime).toLocaleDateString()}
               </dd>
            </div>
          </dl>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
          <h3 className="mb-4 text-lg font-semibold text-slate-800">Address</h3>
          {investor.address ? (
            <address className="not-italic text-sm text-slate-600 space-y-1">
              <p>{investor.address.street || "No street provided"}</p>
              <p>
                 {investor.address.city || ""}{investor.address.city && investor.address.province ? ", " : ""}
                 {investor.address.province || ""}
              </p>
              <p>
                 {investor.address.postalCode || ""}
                 {investor.address.postalCode && investor.address.country ? " - " : ""}
                 {investor.address.country || ""}
              </p>
            </address>
          ) : (
            <p className="text-sm text-slate-500 italic">No address on file.</p>
          )}
        </div>
      </div>

       <div className="rounded-xl border border-slate-200 bg-white shadow-sm overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200">
             <h3 className="text-lg font-semibold text-slate-800">Linked Bank Accounts</h3>
        </div>
         {bankLoading ? (
            <p className="p-6 text-sm text-slate-500">Loading bank accounts...</p>
         ) : (!bankAccounts || bankAccounts.length === 0) ? (
            <p className="p-6 text-sm text-slate-500">No bank accounts linked to this profile.</p>
         ) : (
           <div className="divide-y divide-slate-100">
              {bankAccounts.map((account: BankAccountDto) => (
                 <div key={account.id} className="p-6 flex items-start justify-between">
                    <div>
                       <div className="font-semibold text-slate-900">
                          {account.bankName}
                          {account.isDefault && (
                             <span className="ml-2 inline-flex items-center rounded bg-blue-100 px-2 py-0.5 text-xs font-medium text-blue-800">
                                Primary
                             </span>
                          )}
                       </div>
                       <div className="text-sm text-slate-600 mt-1">Acct: ****{account.accountNumber.slice(-4)}</div>
                       <div className="text-sm text-slate-600">Holder: {account.accountHolderName}</div>
                    </div>
                    <div>
                         <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${
                            account.status === "Active" ? "bg-green-100 text-green-800" :
                            account.status === "Pending" ? "bg-yellow-100 text-yellow-800" :
                            "bg-slate-100 text-slate-800"
                        }`}>
                           {account.status}
                        </span>
                    </div>
                 </div>
              ))}
           </div>
         )}
       </div>
    </div>
  );
}
