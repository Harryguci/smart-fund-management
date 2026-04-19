"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import {
  useCreateFundMutation,
  useDeleteFundMutation,
  useUpdateFundMutation,
} from "@/features/admin-ops/queries/use-fund-mutations";
import { FundRagPanel } from "@/features/admin-ops/components/fund-rag-panel";
import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";
import { MarketPricePulse } from "@/features/market-data/components/market-price-pulse";
import type { CreateFundRequest, FundSummary, UpdateFundRequest } from "@/lib/api/admin/types";

type FundFormState = {
  fundId: string;
  name: string;
  currency: string;
  nav: string;
  navDate: string;
  aum: string;
  aumChange1d: string;
  cashPercentage: string;
  investorCount: string;
  status: "active" | "pending" | "closed";
};

const DEFAULT_FORM: FundFormState = {
  fundId: "",
  name: "",
  currency: "VND",
  nav: "0",
  navDate: new Date().toISOString().slice(0, 10),
  aum: "0",
  aumChange1d: "0",
  cashPercentage: "0",
  investorCount: "0",
  status: "active",
};

function toFundIdBase(name: string): string {
  const normalized = name
    .trim()
    .toUpperCase()
    .replace(/[^A-Z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .slice(0, 24);
  return normalized || "FUND";
}

export default function AdminFundsPage() {
  const t = useTranslations("Funds");
  const tc = useTranslations("Common");
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const fundsQuery = useFundsSummary();
  const createFundMutation = useCreateFundMutation();
  const updateFundMutation = useUpdateFundMutation();
  const deleteFundMutation = useDeleteFundMutation();
  const [selectedFundId, setSelectedFundId] = React.useState<string | null>(null);
  const [createOpen, setCreateOpen] = React.useState(false);
  const [editFund, setEditFund] = React.useState<FundSummary | null>(null);
  const [deleteFund, setDeleteFund] = React.useState<FundSummary | null>(null);
  const [createForm, setCreateForm] = React.useState<FundFormState>(DEFAULT_FORM);
  const [editForm, setEditForm] = React.useState<FundFormState>(DEFAULT_FORM);
  const [feedback, setFeedback] = React.useState<{ type: "success" | "error"; message: string } | null>(null);

  React.useEffect(() => {
    if (searchParams.get("create") === "1") {
      setCreateOpen(true);
    }
  }, [searchParams]);

  const selectedFund =
    fundsQuery.data?.find((fund) => fund.fundId === selectedFundId) ?? null;

  const closeCreateModal = React.useCallback(() => {
    setCreateOpen(false);
    setCreateForm(DEFAULT_FORM);
    if (searchParams.get("create") === "1") {
      const next = new URLSearchParams(searchParams.toString());
      next.delete("create");
      const query = next.toString();
      router.replace((query ? `${pathname}?${query}` : pathname) as never);
    }
  }, [pathname, router, searchParams]);

  const isCreateFormValid =
    createForm.name.trim().length > 0 &&
    createForm.currency.trim().length > 0;

  const isEditFormValid =
    editForm.name.trim().length > 0 &&
    editForm.currency.trim().length > 0;

  const generatedCreateFundId = React.useMemo(() => {
    const base = toFundIdBase(createForm.name);
    const existing = new Set((fundsQuery.data ?? []).map((fund) => fund.fundId.toUpperCase()));
    if (!existing.has(base)) return base;
    let index = 2;
    while (existing.has(`${base}-${index}`)) {
      index += 1;
    }
    return `${base}-${index}`;
  }, [createForm.name, fundsQuery.data]);

  const createPayload = React.useMemo<CreateFundRequest>(() => ({
    fundId: generatedCreateFundId,
    name: createForm.name.trim(),
    currency: createForm.currency.trim().toUpperCase(),
    status: createForm.status,
  }), [createForm, generatedCreateFundId]);

  const editPayload = React.useMemo<UpdateFundRequest>(() => ({
    name: editForm.name.trim(),
    currency: editForm.currency.trim().toUpperCase(),
    status: editForm.status,
  }), [editForm]);

  const isMutating = createFundMutation.isPending || updateFundMutation.isPending || deleteFundMutation.isPending;

  const mutationError =
    (createFundMutation.error as Error | null)?.message ??
    (updateFundMutation.error as Error | null)?.message ??
    (deleteFundMutation.error as Error | null)?.message;

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">{t("title")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>
      {feedback && (
        <div className={`rounded-lg border px-4 py-3 text-sm ${
          feedback.type === "success"
            ? "border-emerald-500/40 bg-emerald-500/10 text-emerald-200"
            : "border-rose-500/40 bg-rose-500/10 text-rose-200"
        }`}>
          {feedback.message}
        </div>
      )}
      {mutationError && (
        <div className="rounded-lg border border-rose-500/40 bg-rose-500/10 px-4 py-3 text-sm text-rose-200">
          {mutationError}
        </div>
      )}

      <div className="mg-card p-0 overflow-hidden">
        <div className="bg-white/[0.02] px-6 py-3 border-b border-white/5 flex items-center justify-between">
          <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">{t("activePortfolios")}</span>
          <span className="mg-badge mg-badge-accent font-bold">{t("fundsCount", { count: fundsQuery.data?.length ?? 0 })}</span>
        </div>

        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-white/5">
            <thead className="bg-white/[0.01]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colFundDetails")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colNav")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colAum")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colLiquidity")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colInvestors")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colStatus")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colActions")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-white/5 bg-transparent">
              {fundsQuery.isLoading && (
                <tr>
                  <td colSpan={7} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
                      <span className="text-sm text-[var(--mg-text-muted)] font-medium">{t("loadingFunds")}</span>
                    </div>
                  </td>
                </tr>
              )}
              {fundsQuery.error && (
                <tr>
                  <td colSpan={7} className="px-6 py-20 text-center text-sm text-rose-400 font-medium">
                    {t("failedFunds")}
                  </td>
                </tr>
              )}
              {fundsQuery.data?.length === 0 && (
                <tr>
                  <td colSpan={7} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium">
                    {t("noFunds")}
                  </td>
                </tr>
              )}
              {fundsQuery.data?.map((fund) => {
                const isSelected = selectedFundId === fund.fundId;
                return (
                  <tr
                    key={fund.fundId}
                    className={`transition-all duration-200 cursor-pointer group ${
                      isSelected ? "bg-[var(--mg-accent-start)]/10" : "hover:bg-white/[0.03]"
                    }`}
                    onClick={() => setSelectedFundId(fund.fundId)}
                  >
                    <td className="px-6 py-5 align-middle relative">
                      {isSelected && (
                        <div className="absolute left-0 top-1.5 bottom-1.5 w-1 bg-[var(--mg-accent-start)] rounded-r-sm shadow-[0_0_8px_var(--mg-accent-glow)]" />
                      )}
                      <div className="flex flex-col">
                        <span className={`text-sm font-bold transition-colors ${isSelected ? 'text-[var(--mg-accent-start)]' : 'text-white group-hover:text-[var(--mg-accent-start)]'}`}>
                          {fund.name}
                        </span>
                        <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                          {fund.currency} • {fund.fundId}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <div className="flex flex-col items-end">
                        <span className="text-sm font-bold text-white mg-data drop-shadow-[0_0_4px_rgba(255,255,255,0.1)]">
                          {fund.nav.toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 4,
                          })}
                        </span>
                        <span className="text-[10px] font-semibold text-[var(--mg-text-muted)] uppercase mt-0.5">
                          {new Date(fund.navDate).toLocaleDateString()}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <span className="text-sm font-bold text-[var(--mg-success)] mg-data drop-shadow-[0_0_8px_rgba(38,229,165,0.3)]">
                        {fund.aum.toLocaleString(undefined, {
                          style: "currency",
                          currency: fund.currency,
                          maximumFractionDigits: 0,
                        })}
                      </span>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      {fund.cashPercentage != null ? (
                        <span className="text-sm font-bold text-white mg-data opacity-90">
                          {fund.cashPercentage.toFixed(1)}%
                        </span>
                      ) : (
                        <span className="text-xs text-[var(--mg-text-muted)]">{tc("na")}</span>
                      )}
                    </td>
                    <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                      {fund.investorCount ?? 0}
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <span
                        className={`mg-badge ${
                          fund.status === "active" ? "mg-badge-success" : "mg-badge-accent"
                        }`}
                      >
                        {fund.status}
                      </span>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <div className="inline-flex items-center gap-2">
                        <button
                          type="button"
                          className="rounded-md border border-white/20 px-2.5 py-1.5 text-xs text-white hover:bg-white/10"
                          onClick={(e) => {
                            e.stopPropagation();
                            setEditFund(fund);
                            setEditForm({
                              fundId: fund.fundId,
                              name: fund.name,
                              currency: fund.currency,
                              nav: String(fund.nav ?? 0),
                              navDate: fund.navDate ? new Date(fund.navDate).toISOString().slice(0, 10) : "",
                              aum: String(fund.aum ?? 0),
                              aumChange1d: String(fund.aumChange1d ?? 0),
                              cashPercentage: String(fund.cashPercentage ?? 0),
                              investorCount: String(fund.investorCount ?? 0),
                              status: (fund.status ?? "active") as "active" | "pending" | "closed",
                            });
                          }}
                        >
                          {tc("edit")}
                        </button>
                        <button
                          type="button"
                          className="rounded-md border border-rose-500/40 px-2.5 py-1.5 text-xs text-rose-200 hover:bg-rose-500/20"
                          onClick={(e) => {
                            e.stopPropagation();
                            setDeleteFund(fund);
                          }}
                        >
                          {tc("delete")}
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      {selectedFund && (
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_400px]">
          <FundRagPanel fundId={selectedFund.fundId} fundName={selectedFund.name} />
          <div className="space-y-6">
            <MarketPricePulse symbols={["AAPL"]} />
            <MarketSentimentPulse tickers={[selectedFund.fundId]} />
          </div>
        </div>
      )}

      {createOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 p-4" onClick={closeCreateModal}>
          <div className="mg-card w-full max-w-3xl space-y-4" onClick={(e) => e.stopPropagation()}>
            <div className="flex items-center justify-between">
              <h3 className="text-lg font-semibold text-white">{t("createFund")}</h3>
              <button type="button" className="mg-btn-secondary px-3 py-1.5 text-xs" onClick={closeCreateModal}>{tc("close")}</button>
            </div>
            <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("fundIdAuto")}</span>
                <input
                  disabled
                  value={generatedCreateFundId}
                  className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white/60"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("name")}</span>
                <input
                  value={createForm.name}
                  onChange={(e) => setCreateForm((prev) => ({ ...prev, name: e.target.value }))}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                  placeholder={t("placeholderName")}
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("currency")}</span>
                <input
                  value={createForm.currency}
                  onChange={(e) => setCreateForm((prev) => ({ ...prev, currency: e.target.value }))}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("status")}</span>
                <select
                  value={createForm.status}
                  onChange={(e) => setCreateForm((prev) => ({ ...prev, status: e.target.value as "active" | "pending" | "closed" }))}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                >
                  <option value="active">{t("statusActive")}</option>
                  <option value="pending">{t("statusPending")}</option>
                  <option value="closed">{t("statusClosed")}</option>
                </select>
              </label>
            </div>
            <div className="flex justify-end">
              <button
                type="button"
                className="mg-btn-primary px-4 py-2 text-sm"
                disabled={!isCreateFormValid || isMutating}
                onClick={() => {
                  createFundMutation.mutate(createPayload, {
                    onSuccess: () => {
                      setFeedback({ type: "success", message: t("fundCreated", { id: generatedCreateFundId }) });
                      closeCreateModal();
                    },
                  });
                }}
              >
                {createFundMutation.isPending ? tc("creating") : t("createFund")}
              </button>
            </div>
          </div>
        </div>
      )}

      {editFund && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 p-4" onClick={() => setEditFund(null)}>
          <div className="mg-card w-full max-w-3xl space-y-4" onClick={(e) => e.stopPropagation()}>
            <div className="flex items-center justify-between">
              <h3 className="text-lg font-semibold text-white">{t("editFund")}</h3>
              <button type="button" className="mg-btn-secondary px-3 py-1.5 text-xs" onClick={() => setEditFund(null)}>{tc("close")}</button>
            </div>
            <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("fundIdImmutable")}</span>
                <input
                  disabled
                  value={editFund.fundId}
                  className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white/60"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("name")}</span>
                <input
                  value={editForm.name}
                  onChange={(e) => setEditForm((prev) => ({ ...prev, name: e.target.value }))}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("currency")}</span>
                <input
                  value={editForm.currency}
                  onChange={(e) => setEditForm((prev) => ({ ...prev, currency: e.target.value }))}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                />
              </label>
              <label className="flex flex-col gap-1">
                <span className="text-xs font-semibold text-[var(--mg-text-secondary)]">{t("status")}</span>
                <select
                  value={editForm.status}
                  onChange={(e) => setEditForm((prev) => ({ ...prev, status: e.target.value as "active" | "pending" | "closed" }))}
                  className="h-10 rounded-lg border border-white/10 bg-black/30 px-3 text-sm text-white"
                >
                  <option value="active">{t("statusActive")}</option>
                  <option value="pending">{t("statusPending")}</option>
                  <option value="closed">{t("statusClosed")}</option>
                </select>
              </label>
            </div>
            <div className="flex justify-end">
              <button
                type="button"
                className="mg-btn-primary px-4 py-2 text-sm"
                disabled={!isEditFormValid || isMutating}
                onClick={() => {
                  updateFundMutation.mutate(
                    { fundId: editFund.fundId, payload: editPayload },
                    {
                      onSuccess: () => {
                        setFeedback({ type: "success", message: t("fundUpdated", { id: editFund.fundId }) });
                        setEditFund(null);
                      },
                    }
                  );
                }}
              >
                {updateFundMutation.isPending ? tc("saving") : t("saveChanges")}
              </button>
            </div>
          </div>
        </div>
      )}

      {deleteFund && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 p-4" onClick={() => setDeleteFund(null)}>
          <div className="mg-card w-full max-w-lg space-y-4" onClick={(e) => e.stopPropagation()}>
            <h3 className="text-lg font-semibold text-white">{t("softDeleteTitle")}</h3>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              {t("softDeleteBody", { fundId: deleteFund.fundId })}
            </p>
            <div className="flex justify-end gap-2">
              <button type="button" className="mg-btn-secondary px-3 py-1.5 text-xs" onClick={() => setDeleteFund(null)}>
                {tc("cancel")}
              </button>
              <button
                type="button"
                className="rounded-md bg-rose-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-rose-500 disabled:opacity-60"
                disabled={isMutating}
                onClick={() => {
                  deleteFundMutation.mutate(deleteFund.fundId, {
                    onSuccess: () => {
                      setFeedback({ type: "success", message: t("fundClosed", { id: deleteFund.fundId }) });
                      if (selectedFundId === deleteFund.fundId) {
                        setSelectedFundId(null);
                      }
                      setDeleteFund(null);
                    },
                  });
                }}
              >
                {deleteFundMutation.isPending ? t("closing") : t("confirmClose")}
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
