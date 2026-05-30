"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { MoneyInput } from "@/components/money-input";

export function AddCommissionForm(props: {
  orderId: string;
  isLoading: boolean;
  errorMessage: string | null;
  onSubmit: (data: {
    commissionType: string;
    amount: number;
    currency?: string;
    executionId?: string | null;
    description?: string | null;
  }) => void;
}) {
  const t = useTranslations("AdminOrders");
  const [commissionType, setCommissionType] = React.useState("Broker");
  const [amount, setAmount] = React.useState<number>(0);
  const [currency, setCurrency] = React.useState("USD");
  const [description, setDescription] = React.useState("");

  const canSubmit = amount > 0;

  return (
    <form
      className="space-y-4"
      onSubmit={(e) => {
        e.preventDefault();
        if (!canSubmit) return;
        props.onSubmit({
          commissionType,
          amount,
          currency: currency || "USD",
          executionId: null,
          description: description.trim() || null,
        });
      }}
    >
      <div>
        <h4 className="text-sm font-bold text-[var(--mg-text-primary)]">
          {t("addCommissionTitle")}
        </h4>
        <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
          {t("addCommissionSubtitle")}
          {props.orderId.slice(0, 8)}
        </p>
      </div>

      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("commissionType")}
          </label>
          <select
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={commissionType}
            onChange={(e) => setCommissionType(e.target.value)}
          >
            <option value="Broker">{t("commissionBroker")}</option>
            <option value="Exchange">{t("commissionExchange")}</option>
            <option value="Tax">{t("commissionTax")}</option>
            <option value="Fee">{t("commissionFee")}</option>
          </select>
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("currency")}
          </label>
          <input
            type="text"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={currency}
            onChange={(e) => setCurrency(e.target.value)}
          />
        </div>
      </div>

      <div className="space-y-1.5">
        <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
          {t("amount")} <span className="text-rose-400">*</span>
        </label>
        <MoneyInput
          className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
          value={amount || ""}
          onChange={(raw) => setAmount(raw === "" ? 0 : Number(raw))}
        />
      </div>

      <div className="space-y-1.5">
        <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
          {t("description")}
        </label>
        <input
          type="text"
          className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder={t("descriptionPlaceholder")}
        />
      </div>

      {props.errorMessage && (
        <p className="text-xs text-rose-400 font-medium">{props.errorMessage}</p>
      )}

      <div className="flex justify-end">
        <button
          type="submit"
          className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
          disabled={!canSubmit || props.isLoading}
        >
          {props.isLoading ? t("adding") : t("addCommission")}
        </button>
      </div>
    </form>
  );
}
