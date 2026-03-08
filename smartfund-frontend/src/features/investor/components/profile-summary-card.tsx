"use client";

import { ApiError, mapApiError } from "@/lib/api/errors";
import { useInvestorProfile } from "@/features/investor/queries/use-investor-queries";
import { useSession } from "next-auth/react";

import { CreateProfileForm } from "@/features/investor/components/create-profile-form";

export function ProfileSummaryCard() {
  const { data: session } = useSession();
  const userId = session?.user?.id;
  const { data, isLoading, error } = useInvestorProfile(userId);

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
    return <CreateProfileForm />;
  }

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
      <h3 className="mb-4 text-lg font-semibold text-slate-800">Investor Profile</h3>
      <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
        <dl className="space-y-4 text-sm">
          <div>
            <dt className="text-slate-500 font-medium">Full Name</dt>
            <dd className="mt-1 text-slate-900 font-semibold">{data.fullName}</dd>
          </div>
          <div>
            <dt className="text-slate-500 font-medium">Email</dt>
            <dd className="mt-1 text-slate-900">{data.email}</dd>
          </div>
          <div>
             <dt className="text-slate-500 font-medium">Date of Birth</dt>
             <dd className="mt-1 text-slate-900">
                {new Date(data.dateOfBirth).toLocaleDateString()}
             </dd>
          </div>
        </dl>
        <dl className="space-y-4 text-sm">
          <div>
            <dt className="text-slate-500 font-medium">Identity Number</dt>
            <dd className="mt-1 text-slate-900">{data.identityNumber}</dd>
          </div>
          <div>
            <dt className="text-slate-500 font-medium">Status</dt>
            <dd className="mt-1">
              <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${
                data.status === "Active" ? "bg-green-100 text-green-800" :
                data.status === "Pending" ? "bg-yellow-100 text-yellow-800" :
                "bg-slate-100 text-slate-800"
              }`}>
                {data.status}
              </span>
            </dd>
          </div>
           <div>
             <dt className="text-slate-500 font-medium">Member Since</dt>
             <dd className="mt-1 text-slate-900">
                {new Date(data.creationTime).toLocaleDateString()}
             </dd>
          </div>
        </dl>
      </div>
    </div>
  );
}
