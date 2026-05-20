"use client";

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import dynamic from "next/dynamic";
import { useSession } from "next-auth/react";
import { Loader2, Plus, Wallet } from "lucide-react";
import {
  createLiability,
  getLiabilities,
  getLiabilityTypes,
  markLiabilityPaid,
  type CreateLiabilityRequest,
} from "@/lib/api/accounting";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";

const PageHeader = dynamic(
  () => import("@/components/layout/page-header").then((mod) => mod.PageHeader),
  { ssr: false },
);

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-[var(--mg-text-primary)] shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

export default function AccountingLiabilitiesPage() {
  const queryClient = useQueryClient();
  const { data: session } = useSession();
  const token = session?.accessToken ?? "";

  const [fundCode, setFundCode] = useState("");
  const [showForm, setShowForm] = useState(false);
  const [form, setForm] = useState<CreateLiabilityRequest>({
    fundCode: "",
    liabilityType: "ManagementFee",
    amount: 0,
    accruedDate: new Date().toISOString().split("T")[0],
    status: "Pending",
  });

  const fundsQuery = useFundsSummary();
  const funds = useMemo(
    () =>
      (fundsQuery.data ?? []).map((f) => ({
        code: f.fundId,
        name: f.name,
      })),
    [fundsQuery.data],
  );

  const typesQuery = useQuery({
    queryKey: ["liability-types"],
    queryFn: () => getLiabilityTypes(token),
    enabled: Boolean(token),
  });

  const liabilitiesQuery = useQuery({
    queryKey: ["liabilities", fundCode],
    queryFn: () =>
      getLiabilities(
        { fundCode: fundCode || undefined, unpaidOnly: true, maxResultCount: 200 },
        token,
      ),
    enabled: Boolean(token),
  });

  const createMutation = useMutation({
    mutationFn: (body: CreateLiabilityRequest) => createLiability(body, token),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["liabilities"] });
      setShowForm(false);
    },
  });

  const payMutation = useMutation({
    mutationFn: (id: string) => markLiabilityPaid(id, token),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["liabilities"] }),
  });

  const items = liabilitiesQuery.data?.items ?? [];

  return (
    <div className="space-y-6">
      <PageHeader
        title="Debt & payables"
        description="Manage fund liabilities used in NAV (fees, redemptions, taxes)."
        icon={Wallet}
      />

      <div className="mg-card space-y-4 p-4">
        <div className="flex flex-wrap items-end gap-3">
          <div className="min-w-[200px] flex-1">
            <label className="mb-1 block text-xs font-medium text-[var(--mg-text-muted)]">
              Fund
            </label>
            <select
              className={inputClassName}
              value={fundCode}
              onChange={(e) => setFundCode(e.target.value)}
            >
              <option value="">All funds</option>
              {funds.map((f) => (
                <option key={f.code} value={f.code}>
                  {f.name} ({f.code})
                </option>
              ))}
            </select>
          </div>
          <button
            type="button"
            className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2"
            onClick={() => {
              setForm((prev) => ({ ...prev, fundCode: fundCode || prev.fundCode }));
              setShowForm(true);
            }}
          >
            <Plus className="h-4 w-4" />
            Add payable
          </button>
        </div>

        {showForm && (
          <form
            className="grid gap-3 border-t border-[var(--mg-border)] pt-4 md:grid-cols-2"
            onSubmit={(e) => {
              e.preventDefault();
              createMutation.mutate(form);
            }}
          >
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">Fund code</label>
              <input
                className={inputClassName}
                required
                value={form.fundCode}
                onChange={(e) => setForm({ ...form, fundCode: e.target.value })}
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">Type</label>
              <select
                className={inputClassName}
                value={form.liabilityType}
                onChange={(e) => setForm({ ...form, liabilityType: e.target.value })}
              >
                {(typesQuery.data ?? []).map((t) => (
                  <option key={t.code} value={t.code}>
                    {t.displayName}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">Amount (VND)</label>
              <input
                type="number"
                min={0}
                step="0.01"
                className={inputClassName}
                required
                value={form.amount || ""}
                onChange={(e) =>
                  setForm({ ...form, amount: Number.parseFloat(e.target.value) || 0 })
                }
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">Accrued date</label>
              <input
                type="date"
                className={inputClassName}
                required
                value={form.accruedDate}
                onChange={(e) => setForm({ ...form, accruedDate: e.target.value })}
              />
            </div>
            <div className="flex gap-2 md:col-span-2">
              <button type="submit" className="mg-btn-primary px-4 py-2" disabled={createMutation.isPending}>
                {createMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : "Save"}
              </button>
              <button type="button" className="mg-btn-secondary px-4 py-2" onClick={() => setShowForm(false)}>
                Cancel
              </button>
            </div>
          </form>
        )}
      </div>

      <div className="mg-card overflow-x-auto">
        {liabilitiesQuery.isLoading ? (
          <p className="p-6 text-sm text-[var(--mg-text-muted)]">Loading…</p>
        ) : items.length === 0 ? (
          <p className="p-6 text-sm text-[var(--mg-text-muted)]">
            No unpaid liabilities. Fee accrual runs automatically before scheduled NAV.
          </p>
        ) : (
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-[var(--mg-border)] text-left text-[var(--mg-text-muted)]">
                <th className="p-3">Fund</th>
                <th className="p-3">Type</th>
                <th className="p-3 text-right">Amount</th>
                <th className="p-3">Accrued</th>
                <th className="p-3">Status</th>
                <th className="p-3" />
              </tr>
            </thead>
            <tbody>
              {items.map((row) => (
                <tr key={row.id} className="border-b border-[var(--mg-border)]/60">
                  <td className="p-3">{row.fundCode}</td>
                  <td className="p-3">{row.liabilityTypeDisplay || row.liabilityType}</td>
                  <td className="p-3 text-right tabular-nums">
                    {row.amount.toLocaleString()} {row.currency}
                  </td>
                  <td className="p-3">{new Date(row.accruedDate).toLocaleDateString()}</td>
                  <td className="p-3">{row.status}</td>
                  <td className="p-3 text-right">
                    {row.status !== "Paid" && (
                      <button
                        type="button"
                        className="text-xs text-[var(--mg-accent-start)] hover:underline"
                        disabled={payMutation.isPending}
                        onClick={() => payMutation.mutate(row.id)}
                      >
                        Mark paid
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
