"use client";

import { ApiError, mapApiError } from "@/lib/api/errors";
import { useInvestorProfile } from "@/features/investor/queries/use-investor-profile";

export function ProfileSummaryCard() {
  const { data, isLoading, error } = useInvestorProfile();

  if (isLoading) {
    return <p className="text-sm text-slate-600">Loading profile...</p>;
  }

  if (error) {
    const message =
      error instanceof ApiError
        ? mapApiError(error.status, error.code)
      : typeof error === "object" && error && "status" in error
        ? mapApiError((error as { status: number }).status)
        : "Failed to load profile.";
    return (
      <div className="rounded border border-rose-200 bg-rose-50 p-4 text-rose-800">
        {message}
      </div>
    );
  }

  if (!data) {
    return <p className="text-sm text-slate-600">No profile data available.</p>;
  }

  return (
    <div className="rounded border bg-white p-4 shadow-sm">
      <h3 className="mb-3 text-base font-semibold">Investor Profile Snapshot</h3>
      <dl className="space-y-1 text-sm">
        <div className="flex justify-between gap-4">
          <dt className="text-slate-500">Name</dt>
          <dd>{data.fullName}</dd>
        </div>
        <div className="flex justify-between gap-4">
          <dt className="text-slate-500">Email</dt>
          <dd>{data.email}</dd>
        </div>
        <div className="flex justify-between gap-4">
          <dt className="text-slate-500">Status</dt>
          <dd>{data.status}</dd>
        </div>
      </dl>
    </div>
  );
}
