"use client";

import { useAdminInvestorDetail, useAdminInvestorStatusMutation, useAdminInvestorBankAccounts } from "@/features/admin/queries/use-admin-investors";
import { PageHeader } from "@/components/layout/page-header";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import { ArrowLeft, CheckCircle, XCircle, AlertTriangle, User, MapPin, Landmark, Calendar, Mail, Phone, Hash, ShieldCheck, Clock, Pencil } from "lucide-react";
import Link from "next/link";
import { BankAccountDto } from "@/lib/api/investor-types";
import { Modal } from "antd";

// Helper to map numeric status to string labels
const getStatusLabel = (status: any) => {
  if (typeof status === 'string') return status;
  switch (status) {
    case 0: return "Pending";
    case 1: return "Active";
    case 2: return "Suspended";
    case 3: return "Inactive";
    default: return "Unknown";
  }
};

export default function AdminInvestorDetailPage() {
  const params = useParams();
  const id = params.id as string;
  const router = useRouter();
  const searchParams = useSearchParams();
  const fromNotification = searchParams.get("fromNotification") === "1";
  const actionContext = searchParams.get("actionContext");

  const { data: investor, isLoading, error } = useAdminInvestorDetail(id);
   const { data: bankAccounts, isLoading: bankLoading } = useAdminInvestorBankAccounts(id);
  const statusMutation = useAdminInvestorStatusMutation();
  const [modal, contextHolder] = Modal.useModal();

  const handleStatusChange = (status: "activate" | "suspend" | "deactivate") => {
    if (!investor) return;
    const actionText = status === "activate" ? "Activate" : status === "suspend" ? "Suspend" : "Deactivate";
    
    modal.confirm({
      title: `${actionText} Investor`,
      content: `Are you sure you want to ${actionText.toLowerCase()} this user?`,
      centered: true,
      okText: actionText,
      okButtonProps: { 
        danger: status === "deactivate",
        className: status === "activate" ? "bg-emerald-500" : status === "suspend" ? "bg-amber-500" : "bg-rose-500"
      },
      onOk: () => {
        statusMutation.mutate({ id: investor.id, action: status });
      },
    });
  };

  if (isLoading) {
    return (
      <div className="space-y-6">
        <div className="h-6 w-32 bg-white/5 rounded-md animate-pulse" />
        <div className="mg-card animate-pulse space-y-4">
          <div className="h-8 w-64 bg-white/5 rounded-md" />
          <div className="h-4 w-96 bg-white/5 rounded-md" />
        </div>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <div className="mg-card h-64 animate-pulse" />
          <div className="mg-card h-64 animate-pulse" />
        </div>
      </div>
    );
  }

  if (error || !investor) {
    return (
      <div className="p-6">
        <div className="mg-card border-rose-500/30 bg-rose-500/5 text-rose-200">
          <div className="flex items-center gap-3">
            <XCircle className="w-5 h-5" />
            <span>Failed to load investor details. The requested profile may not exist.</span>
          </div>
        </div>
        <button 
          onClick={() => router.back()} 
          className="mt-6 inline-flex items-center text-sm font-bold text-[var(--mg-accent-start)] hover:underline"
        >
          <ArrowLeft className="mr-2 h-4 w-4" /> Go Back
        </button>
      </div>
    );
  }

  const investorStatus = getStatusLabel(investor.status);

  return (
    <div className="space-y-6">
      {contextHolder}
      {fromNotification && (
        <div className="mg-card border border-[var(--mg-accent-start)]/30 bg-[var(--mg-accent-start)]/10 text-[var(--mg-text-primary)]">
          Opened from notification. Review this investor and continue with the {actionContext ?? "pending_review"} flow.
        </div>
      )}
      <Link href={"/admin/investors" as any} className="inline-flex items-center text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-widest hover:text-[var(--mg-text-primary)] transition-colors group">
        <ArrowLeft className="mr-2 h-3.5 w-3.5 group-hover:-translate-x-1 transition-transform" />
        Back to Investors
      </Link>

      <PageHeader
        title={investor.fullName}
        description={`Investor ID: ${investor.id}`}
        action={
          <div className="flex flex-wrap gap-2">
            <Link
              href={`/admin/investors/${investor.id}/edit` as any}
              className="mg-btn-secondary py-2.5 px-5 flex items-center gap-2 text-sm"
            >
              <Pencil size={16} /> Edit
            </Link>
            {investorStatus !== "Active" && (
              <button
                onClick={() => handleStatusChange("activate")}
                disabled={statusMutation.isPending}
                className="mg-btn-success py-2.5 px-5 flex items-center gap-2 text-sm shadow-[0_4px_16px_rgba(16,185,129,0.2)]"
              >
                <CheckCircle size={16} /> Activate
              </button>
            )}
            {investorStatus !== "Suspended" && (
              <button
                onClick={() => handleStatusChange("suspend")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-xl bg-amber-500/10 border border-amber-500/30 px-5 py-2.5 text-sm font-bold text-amber-400 hover:bg-amber-500/20 transition-all disabled:opacity-50"
              >
                <AlertTriangle size={16} /> Suspend
              </button>
            )}
            {investorStatus !== "Inactive" && investorStatus !== "Pending" && (
              <button
                onClick={() => handleStatusChange("deactivate")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-xl bg-rose-500/10 border border-rose-500/30 px-5 py-2.5 text-sm font-bold text-rose-400 hover:bg-rose-500/20 transition-all disabled:opacity-50"
              >
                <XCircle size={16} /> Deactivate
              </button>
            )}
          </div>
        }
      />

      <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
        <div className="mg-card lg:col-span-2">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
              <User className="w-5 h-5" />
            </div>
            <h3 className="text-xl font-bold text-[var(--mg-text-primary)] tracking-tight">Profile Information</h3>
          </div>
          
          <dl className="grid grid-cols-1 sm:grid-cols-2 gap-x-8 gap-y-6">
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <ShieldCheck className="w-3 h-3" /> Status
              </dt>
              <dd>
                <span className={`mg-badge ${
                  investorStatus === "Active" ? "mg-badge-success" :
                  investorStatus === "Pending" ? "mg-badge-accent font-bold" :
                  investorStatus === "Suspended" ? "bg-amber-500/10 text-amber-400 border border-amber-500/30 font-bold" :
                  "bg-white/5 text-[var(--mg-text-muted)] border border-white/10"
                }`}>
                  {investorStatus}
                </span>
              </dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Mail className="w-3 h-3" /> Email Address
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)] truncate">{investor.email}</dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Phone className="w-3 h-3" /> Phone Number
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)]">{investor.phone}</dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Hash className="w-3 h-3" /> Identity Number
              </dt>
              <dd className="text-sm font-bold text-[var(--mg-text-primary)] mg-data tracking-wide">{investor.identityNumber}</dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Calendar className="w-3 h-3" /> Date of Birth
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)]">
                {new Date(investor.dateOfBirth).toLocaleDateString()}
              </dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Clock className="w-3 h-3" /> Member Since
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)]">
                {new Date(investor.creationTime).toLocaleDateString()}
              </dd>
            </div>
          </dl>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
              <MapPin className="w-5 h-5" />
            </div>
            <h3 className="text-xl font-bold text-[var(--mg-text-primary)] tracking-tight">Residential Address</h3>
          </div>
          
          {investor.address ? (
            <address className="not-italic space-y-4">
              <div className="space-y-1">
                <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">Street</div>
                <div className="text-sm font-medium text-[var(--mg-text-primary)] leading-relaxed">{investor.address.street || "No street provided"}</div>
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">City</div>
                  <div className="text-sm font-medium text-[var(--mg-text-primary)]">{investor.address.city || "—"}</div>
                </div>
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">Province</div>
                  <div className="text-sm font-medium text-[var(--mg-text-primary)]">{investor.address.province || "—"}</div>
                </div>
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">Postal Code</div>
                  <div className="text-sm font-bold text-[var(--mg-text-primary)] mg-data">{investor.address.postalCode || "—"}</div>
                </div>
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">Country</div>
                  <div className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">{investor.address.country || "—"}</div>
                </div>
              </div>
            </address>
          ) : (
            <div className="flex flex-col items-center justify-center h-48 border-2 border-dashed border-white/5 rounded-2xl bg-white/[0.02]">
              <MapPin className="w-8 h-8 text-white/10 mb-2" />
              <p className="text-sm text-[var(--mg-text-muted)] font-medium">No address on file</p>
            </div>
          )}
        </div>
      </div>

      <div className="mg-card overflow-hidden !p-0 border-white/5">
        <div className="px-8 py-6 border-b border-white/5 flex items-center justify-between bg-white/[0.02]">
           <div className="flex items-center gap-3">
              <div className="w-8 h-8 rounded-lg bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)]">
                <Landmark className="w-4 h-4" />
              </div>
              <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">Linked Bank Accounts</h3>
           </div>
           {bankAccounts && bankAccounts.length > 0 && (
             <span className="mg-badge bg-white/5 text-[var(--mg-text-muted)] border-white/10">{bankAccounts.length} Total</span>
           )}
        </div>
        
        {bankLoading ? (
           <div className="p-12 text-center space-y-4">
              <div className="inline-block animate-spin rounded-full h-8 w-8 border-2 border-white/10 border-t-[var(--mg-accent-start)]" />
              <p className="text-sm text-[var(--mg-text-muted)] font-medium">Authenticating bank records...</p>
           </div>
        ) : (!bankAccounts || bankAccounts.length === 0) ? (
           <div className="p-12 text-center flex flex-col items-center">
              <Landmark className="w-12 h-12 text-white/5 mb-4" />
              <p className="text-sm text-[var(--mg-text-muted)] font-medium max-w-xs px-6">
                No verified bank accounts are currently linked to this investor profile.
              </p>
           </div>
        ) : (
          <div className="divide-y divide-white/[0.03]">
             {bankAccounts.map((account: BankAccountDto) => (
                <div key={account.id} className="px-8 py-6 flex items-center justify-between hover:bg-white/[0.01] transition-colors">
                   <div className="flex items-center gap-4">
                      <div className="w-12 h-12 rounded-xl bg-black/40 border border-white/5 flex items-center justify-center text-[var(--mg-text-muted)]">
                         <Landmark className="w-6 h-6" />
                      </div>
                      <div>
                         <div className="flex items-center gap-2 font-bold text-[var(--mg-text-primary)] text-base">
                            {account.bankName}
                            {account.isDefault && (
                               <span className="mg-badge-success text-[10px] py-0 px-2 h-5 flex items-center shadow-[0_0_8px_rgba(16,115,129,0.3)]">
                                  Primary
                               </span>
                            )}
                         </div>
                         <div className="flex items-center gap-3 mt-1 text-xs text-[var(--mg-text-muted)] font-medium uppercase tracking-wider">
                            <span>Acct: <span className="text-[var(--mg-text-primary)] mg-data tracking-widest ml-1">****{account.accountNumber.slice(-4)}</span></span>
                            <span className="w-1 h-1 rounded-full bg-white/20" />
                            <span>Holder: <span className="text-[var(--mg-text-primary)]/80">{account.accountHolderName}</span></span>
                         </div>
                      </div>
                   </div>
                   <div>
                        <span className={`mg-badge ${
                           account.status === "Active" ? "mg-badge-success" :
                           account.status === "Pending" ? "mg-badge-accent shadow-none opacity-70" :
                           "bg-white/5 text-[var(--mg-text-muted)] border-white/10"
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
