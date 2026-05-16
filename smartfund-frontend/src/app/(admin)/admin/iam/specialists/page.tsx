"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { PageHeader } from "@/components/layout/page-header";
import { usePermissions } from "@/lib/auth/permissions";
import { ApiError, mapApiError } from "@/lib/api/errors";
import {
  approveSpecialistRegistration,
  listPendingSpecialistRegistrations,
  rejectSpecialistRegistration,
} from "@/lib/api/admin/specialist-registrations";
import { useState } from "react";

const STAFFING_PERMISSION = "SmartFund.Staffing.ApproveSpecialistRegistration";

export default function AdminSpecialistRegistrationsPage() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const { hasPermission, isLoading: permLoading } = usePermissions();
  const queryClient = useQueryClient();
  const [actionError, setActionError] = useState<string | null>(null);

  const canStaff = hasPermission(STAFFING_PERMISSION);

  const pendingQuery = useQuery({
    queryKey: ["specialist-registrations-pending", accessToken],
    queryFn: () => listPendingSpecialistRegistrations(accessToken!),
    enabled: Boolean(accessToken) && canStaff,
  });

  const approveMutation = useMutation({
    mutationFn: (id: string) => approveSpecialistRegistration(id, accessToken!),
    onSuccess: () => {
      setActionError(null);
      void queryClient.invalidateQueries({ queryKey: ["specialist-registrations-pending"] });
    },
    onError: (e: unknown) => {
      setActionError(e instanceof ApiError ? e.message || mapApiError(e.status, e.code) : "Approve failed.");
    },
  });

  const rejectMutation = useMutation({
    mutationFn: (id: string) => rejectSpecialistRegistration(id, accessToken!),
    onSuccess: () => {
      setActionError(null);
      void queryClient.invalidateQueries({ queryKey: ["specialist-registrations-pending"] });
    },
    onError: (e: unknown) => {
      setActionError(e instanceof ApiError ? e.message || mapApiError(e.status, e.code) : "Reject failed.");
    },
  });

  if (permLoading) {
    return (
      <div className="space-y-6">
        <PageHeader title="Specialist applications" description="Loading permissions…" />
      </div>
    );
  }

  if (!canStaff) {
    return (
      <div className="space-y-6">
        <PageHeader
          title="Specialist applications"
          description="Approve or reject pending specialist (FinanceSpecialist) registration requests."
        />
        <div className="mg-card p-6 rounded-2xl border border-[var(--mg-border)] text-sm text-[var(--mg-text-secondary)]">
          You do not have permission to manage specialist registrations (
          <code className="text-xs opacity-80">{STAFFING_PERMISSION}</code>).
        </div>
      </div>
    );
  }

  const rows = pendingQuery.data ?? [];
  const busyId =
    approveMutation.isPending && approveMutation.variables != null
      ? approveMutation.variables
      : rejectMutation.isPending && rejectMutation.variables != null
        ? rejectMutation.variables
        : null;

  return (
    <div className="space-y-8">
      <PageHeader
        title="Specialist applications"
        description="Pending self-service applications. Approving activates the user and assigns the FinanceSpecialist role."
      />

      {actionError && (
        <div className="rounded-xl border border-rose-500/30 bg-rose-500/10 px-4 py-3 text-sm text-[var(--mg-danger)]">
          {actionError}
        </div>
      )}

      <div className="mg-card p-0 overflow-hidden rounded-2xl border border-[var(--mg-border)]">
        {pendingQuery.isLoading ? (
          <div className="p-8 text-sm text-[var(--mg-text-muted)]">Loading pending applications…</div>
        ) : pendingQuery.isError ? (
          <div className="p-8 text-sm text-rose-300">Could not load pending applications.</div>
        ) : rows.length === 0 ? (
          <div className="p-8 text-sm text-[var(--mg-text-secondary)]">No pending specialist applications.</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
              <thead className="bg-[var(--mg-bg-subtle)]">
                <tr>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    User
                  </th>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Department
                  </th>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Reason
                  </th>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Submitted
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Actions
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border-ghost)]">
                {rows.map((r) => (
                  <tr key={r.id} className="hover:bg-[var(--mg-bg-subtle)]">
                    <td className="px-6 py-4 text-sm">
                      <div className="font-medium text-[var(--mg-text-primary)]">{r.userName ?? "—"}</div>
                      <div className="text-xs text-[var(--mg-text-muted)]">{r.email ?? r.userId}</div>
                    </td>
                    <td className="px-6 py-4 text-sm text-[var(--mg-text-secondary)]">{r.department}</td>
                    <td className="px-6 py-4 text-sm text-[var(--mg-text-secondary)] max-w-md whitespace-pre-wrap">
                      {r.reason}
                    </td>
                    <td className="px-6 py-4 text-xs text-[var(--mg-text-muted)] whitespace-nowrap">
                      {new Date(r.creationTime).toLocaleString()}
                    </td>
                    <td className="px-6 py-4 text-right space-x-2 whitespace-nowrap">
                      <button
                        type="button"
                        disabled={busyId !== null}
                        onClick={() => approveMutation.mutate(r.id)}
                        className="mg-btn-primary py-1.5 px-3 text-xs disabled:opacity-50"
                      >
                        {busyId === r.id && approveMutation.isPending ? "Approving…" : "Approve"}
                      </button>
                      <button
                        type="button"
                        disabled={busyId !== null}
                        onClick={() => {
                          if (globalThis.confirm("Reject this application? The user will remain inactive.")) {
                            rejectMutation.mutate(r.id);
                          }
                        }}
                        className="rounded-lg border border-[var(--mg-border-strong)] px-3 py-1.5 text-xs text-[var(--mg-text-secondary)] hover:bg-[var(--mg-surface-hover)] disabled:opacity-50"
                      >
                        {busyId === r.id && rejectMutation.isPending ? "Rejecting…" : "Reject"}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
