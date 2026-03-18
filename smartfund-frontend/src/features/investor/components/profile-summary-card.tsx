"use client";

import { ApiError, mapApiError } from "@/lib/api/errors";
import { useInvestorProfile } from "@/features/investor/queries/use-investor-queries";
import { useSession } from "next-auth/react";

import { CreateProfileForm } from "@/features/investor/components/create-profile-form";

const INVESTOR_STATUS_LABELS: Record<string, string> = {
  "0": "Pending",
  "1": "Active",
  "2": "Suspended",
  "3": "Inactive",
  "4": "RequiresKyc",
  "5": "ComplianceReview",
  "6": "Rejected",
  Pending: "Pending",
  Active: "Active",
  Suspended: "Suspended",
  Inactive: "Inactive",
  RequiresKyc: "RequiresKyc",
  ComplianceReview: "ComplianceReview",
  Rejected: "Rejected",
};

function getInvestorStatusLabel(status: unknown): string {
  if (status == null) return "Unknown";
  const key = String(status);
  return INVESTOR_STATUS_LABELS[key] ?? "Unknown";
}

export function ProfileSummaryCard() {
  const { data: session } = useSession();
  const userId = session?.user?.id;
  const { data, isLoading, error } = useInvestorProfile(userId);

  if (isLoading) {
    return (
      <div className="mg-card animate-pulse">
        <div className="h-6 w-32 bg-white/5 rounded-md" />
        <div className="mt-6 grid grid-cols-2 gap-6">
          <div className="space-y-4">
            <div className="h-10 w-full bg-white/5 rounded-md" />
            <div className="h-10 w-full bg-white/5 rounded-md" />
          </div>
          <div className="space-y-4">
            <div className="h-10 w-full bg-white/5 rounded-md" />
            <div className="h-10 w-full bg-white/5 rounded-md" />
          </div>
        </div>
      </div>
    );
  }

  if (error) {
    const message =
      error instanceof ApiError
        ? mapApiError(error.status, error.code)
      : typeof error === "object" && error && "status" in error
        ? mapApiError((error as { status: number }).status)
        : "Failed to load profile.";
    return (
      <div className="mg-card border-rose-500/30 bg-rose-500/5 text-rose-200">
        {message}
      </div>
    );
  }

  if (!data) {
    return <CreateProfileForm />;
  }

  return (
    <div className="mg-card">
      <h3 className="mb-6 text-xl font-bold text-white tracking-tight">Investor Profile</h3>
      <div className="grid grid-cols-1 gap-8 md:grid-cols-2">
        <dl className="space-y-6">
          <div>
            <dt className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">Full Name</dt>
            <dd className="text-base font-bold text-white leading-none">{data.fullName}</dd>
          </div>
          <div>
            <dt className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">Email</dt>
            <dd className="text-base font-medium text-[var(--mg-text-secondary)] leading-none">{data.email}</dd>
          </div>
          <div>
             <dt className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">Date of Birth</dt>
             <dd className="text-base font-medium text-[var(--mg-text-secondary)] leading-none">
                {new Date(data.dateOfBirth).toLocaleDateString()}
             </dd>
          </div>
        </dl>
        <dl className="space-y-6">
          <div>
            <dt className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">Identity Number</dt>
            <dd className="text-base font-bold text-white leading-none mg-data">{data.identityNumber}</dd>
          </div>
          <div>
            <dt className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">Status</dt>
            <dd className="mt-1">
              {(() => {
                const label = getInvestorStatusLabel(data.status);
                const badgeClass =
                  label === "Active"
                    ? "mg-badge-success"
                    : label === "Pending"
                      ? "mg-badge-accent opacity-80"
                      : "bg-white/5 text-[var(--mg-text-muted)] border border-white/10";
                return (
                  <span className={`mg-badge ${badgeClass}`}>
                    {label}
                  </span>
                );
              })()}
            </dd>
          </div>
           <div>
             <dt className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">Member Since</dt>
             <dd className="text-base font-medium text-[var(--mg-text-secondary)] leading-none">
                {new Date(data.creationTime).toLocaleDateString()}
             </dd>
          </div>
        </dl>
      </div>
    </div>
  );
}
