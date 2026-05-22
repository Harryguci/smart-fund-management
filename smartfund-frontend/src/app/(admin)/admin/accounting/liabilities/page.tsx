"use client";

import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import dynamic from "next/dynamic";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { Loader2, Plus } from "lucide-react";
import {
  createLiability,
  getLiabilities,
  getLiabilityTypes,
  markLiabilityPaid,
  type CreateLiabilityRequest,
} from "@/lib/api/accounting";
import { mapApiError } from "@/lib/api/errors";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";

const PageHeader = dynamic(
  () => import("@/components/layout/page-header").then((mod) => mod.PageHeader),
  { ssr: false },
);

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-[var(--mg-text-primary)] shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

const vndNumberFormatter = new Intl.NumberFormat("vi-VN", {
  maximumFractionDigits: 0,
});

function parseVndInput(value: string): number {
  const digits = value.replace(/[^\d]/g, "");
  return digits ? Number.parseInt(digits, 10) : 0;
}

function formatVndInput(value: number): string {
  if (!Number.isFinite(value) || value <= 0) {
    return "";
  }

  return vndNumberFormatter.format(Math.trunc(value));
}

function formatStatus(
  status: string | undefined,
  t: (key: "status.Pending" | "status.Paid") => string,
): string {
  if (status === "Pending" || status === "Paid") {
    return t(`status.${status}`);
  }
  return status ?? "";
}

export default function AccountingLiabilitiesPage() {
  const t = useTranslations("Liabilities");
  const tc = useTranslations("Common");
  const queryClient = useQueryClient();
  const { data: session } = useSession();
  const token = session?.accessToken ?? "";

  const [fundCode, setFundCode] = useState("");
  const [showForm, setShowForm] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [form, setForm] = useState<CreateLiabilityRequest>({
    fundCode: "",
    liabilityType: "",
    amount: 0,
    accruedDate: new Date().toISOString().split("T")[0],
    status: "Pending",
    currency: "VND",
  });
  const [amountInput, setAmountInput] = useState("");

  const fundsQuery = useFundsSummary();
  const funds = useMemo(
    () =>
      (fundsQuery.data ?? []).map((f) => ({
        code: f.fundId,
        name: f.name,
      })),
    [fundsQuery.data],
  );
  const fundsLoading = fundsQuery.isLoading;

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
      setFormError(null);
      setShowForm(false);
      setAmountInput("");
    },
    onError: (error: { status?: number; code?: string; message?: string }) => {
      setFormError(
        error.status ? mapApiError(error.status, error.code) : error.message ?? t("createError"),
      );
    },
  });

  const payMutation = useMutation({
    mutationFn: (id: string) => markLiabilityPaid(id, token),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["liabilities"] }),
  });

  const items = liabilitiesQuery.data?.items ?? [];

  useEffect(() => {
    const firstType = typesQuery.data?.[0]?.code;
    if (!firstType) {
      return;
    }

    setForm((current) =>
      current.liabilityType ? current : { ...current, liabilityType: firstType },
    );
  }, [typesQuery.data]);

  const liabilityTypes = typesQuery.data ?? [];
  const canSubmit =
    Boolean(form.fundCode) &&
    Boolean(form.liabilityType) &&
    form.amount > 0 &&
    Boolean(form.accruedDate);

  return (
    <div className="space-y-6">
      <PageHeader
        title={t("title")}
        description={t("description")}
      />

      <div className="mg-card space-y-4 p-4">
        <div className="flex flex-wrap items-end gap-3">
          <div className="min-w-[200px] flex-1">
            <label className="mb-1 block text-xs font-medium text-[var(--mg-text-muted)]">
              {t("fund")}
            </label>
            <select
              className={inputClassName}
              value={fundCode}
              onChange={(e) => setFundCode(e.target.value)}
              disabled={fundsLoading}
            >
              <option value="">{t("allFunds")}</option>
              {funds.map((f) => (
                <option key={f.code} value={f.code}>
                  {f.code} - {f.name}
                </option>
              ))}
            </select>
          </div>
          <button
            type="button"
            className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2"
            onClick={() => {
              setFormError(null);
              setForm((prev) => ({
                ...prev,
                fundCode: fundCode || prev.fundCode,
                liabilityType: prev.liabilityType || liabilityTypes[0]?.code || "",
                currency: "VND",
              }));
              setAmountInput(formatVndInput(form.amount));
              setShowForm(true);
            }}
          >
            <Plus className="h-4 w-4" />
            {t("addPayable")}
          </button>
        </div>

        {showForm && (
          <form
            className="grid gap-3 border-t border-[var(--mg-border)] pt-4 md:grid-cols-2"
            onSubmit={(e) => {
              e.preventDefault();
              setFormError(null);
              createMutation.mutate(form);
            }}
          >
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">
                {t("fund")}
              </label>
              <select
                className={inputClassName}
                required
                value={form.fundCode}
                onChange={(e) => setForm({ ...form, fundCode: e.target.value })}
                disabled={fundsLoading}
              >
                <option value="">{t("selectFund")}</option>
                {funds.map((f) => (
                  <option key={f.code} value={f.code}>
                    {f.code} - {f.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">
                {t("type")}
              </label>
              <select
                className={inputClassName}
                value={form.liabilityType}
                onChange={(e) => setForm({ ...form, liabilityType: e.target.value })}
                disabled={typesQuery.isLoading || liabilityTypes.length === 0}
                required
              >
                <option value="" disabled>
                  {typesQuery.isLoading ? t("loadingTypes") : t("selectType")}
                </option>
                {liabilityTypes.map((typeItem) => (
                  <option key={typeItem.code} value={typeItem.code}>
                    {typeItem.displayName}
                  </option>
                ))}
              </select>
              {typesQuery.isError ? (
                <p className="mt-1 text-xs text-red-500">{t("loadTypesError")}</p>
              ) : null}
            </div>
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">
                {t("amountVnd")}
              </label>
              <div className="relative">
                <input
                  type="text"
                  inputMode="numeric"
                  className={`${inputClassName} pr-14`}
                  required
                  placeholder={t("amountPlaceholder")}
                  value={amountInput}
                  onChange={(e) => {
                    const amount = parseVndInput(e.target.value);
                    setAmountInput(formatVndInput(amount));
                    setForm({ ...form, amount });
                  }}
                />
                <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs font-medium uppercase text-[var(--mg-text-muted)]">
                  VND
                </span>
              </div>
            </div>
            <div>
              <label className="mb-1 block text-xs text-[var(--mg-text-muted)]">
                {t("accruedDate")}
              </label>
              <input
                type="date"
                className={inputClassName}
                required
                value={form.accruedDate}
                onChange={(e) => setForm({ ...form, accruedDate: e.target.value })}
              />
            </div>
            {formError ? (
              <p className="text-sm text-red-500 md:col-span-2">{formError}</p>
            ) : null}
            <div className="flex gap-2 md:col-span-2">
              <button
                type="submit"
                className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2"
                disabled={createMutation.isPending || !canSubmit}
              >
                {createMutation.isPending ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : null}
                {createMutation.isPending ? tc("saving") : tc("save")}
              </button>
              <button
                type="button"
                className="mg-btn-secondary px-4 py-2"
                onClick={() => setShowForm(false)}
              >
                {tc("cancel")}
              </button>
            </div>
          </form>
        )}
      </div>

      <div className="mg-card overflow-x-auto">
        {liabilitiesQuery.isLoading ? (
          <p className="p-6 text-sm text-[var(--mg-text-muted)]">{t("loading")}</p>
        ) : liabilitiesQuery.isError ? (
          <p className="p-6 text-sm text-red-500">{t("loadLiabilitiesError")}</p>
        ) : items.length === 0 ? (
          <p className="p-6 text-sm text-[var(--mg-text-muted)]">{t("empty")}</p>
        ) : (
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-[var(--mg-border)] text-left text-[var(--mg-text-muted)]">
                <th className="p-3">{t("colFund")}</th>
                <th className="p-3">{t("colType")}</th>
                <th className="p-3 text-right">{t("colAmount")}</th>
                <th className="p-3">{t("colAccrued")}</th>
                <th className="p-3">{t("colStatus")}</th>
                <th className="p-3" />
              </tr>
            </thead>
            <tbody>
              {items.map((row) => (
                <tr key={row.id} className="border-b border-[var(--mg-border)]/60">
                  <td className="p-3">{row.fundCode}</td>
                  <td className="p-3">{row.liabilityTypeDisplay || row.liabilityType}</td>
                  <td className="p-3 text-right tabular-nums">
                    {vndNumberFormatter.format(row.amount)} {row.currency}
                  </td>
                  <td className="p-3">{new Date(row.accruedDate).toLocaleDateString()}</td>
                  <td className="p-3">{formatStatus(row.status, t)}</td>
                  <td className="p-3 text-right">
                    {row.status !== "Paid" && (
                      <button
                        type="button"
                        className="text-xs text-[var(--mg-accent-start)] hover:underline"
                        disabled={payMutation.isPending}
                        onClick={() => payMutation.mutate(row.id)}
                      >
                        {t("markPaid")}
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
