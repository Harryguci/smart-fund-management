"use client";

import * as React from "react";
import Link from "next/link";
import type { Route } from "next";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation } from "@tanstack/react-query";
import { message } from "antd";
import { MoneyInput } from "@/components/money-input";
import { upsertPriceOverride } from "@/lib/api/market-data";
import type { TradingExecution, TradingOrder } from "@/lib/api/admin/types";

export function IlliquidAppraisalPanel(props: {
  order: TradingOrder;
  executions: TradingExecution[] | undefined;
  dismissed: boolean;
  onDismiss: () => void;
}) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const lastExecutionPrice = React.useMemo(() => {
    if (!props.executions || props.executions.length === 0) return null;
    const sorted = [...props.executions].sort(
      (a, b) =>
        new Date(b.executedAt).getTime() - new Date(a.executedAt).getTime(),
    );
    return sorted[0]?.executedPrice ?? null;
  }, [props.executions]);

  const [price, setPrice] = React.useState<number | "">(
    lastExecutionPrice ?? "",
  );
  const [reason, setReason] = React.useState("");

  React.useEffect(() => {
    if (lastExecutionPrice != null) {
      setPrice(lastExecutionPrice);
    }
  }, [lastExecutionPrice]);

  const appraisalMutation = useMutation({
    mutationFn: () =>
      upsertPriceOverride(
        {
          symbol: props.order.symbol,
          overridePrice: Number(price),
          reason: reason.trim(),
        },
        accessToken ?? "",
      ),
    onSuccess: () => {
      message.success(t("appraisalSaved"));
      props.onDismiss();
    },
    onError: (err: Error) => {
      message.error(err.message || t("appraisalFailed"));
    },
  });

  if (props.dismissed) return null;

  const canSubmit =
    price !== "" && Number(price) > 0 && reason.trim().length > 0;

  return (
    <div className="mg-card border border-purple-500/20 bg-purple-500/5">
      <div className="flex items-start justify-between gap-3 mb-4">
        <div>
          <h4 className="text-sm font-bold text-[var(--mg-text-primary)]">
            {t("appraisalPanelTitle")}
          </h4>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
            {t("appraisalPanelHint", { symbol: props.order.symbol })}
          </p>
        </div>
        <button
          type="button"
          className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
          onClick={props.onDismiss}
        >
          {t("skipAppraisal")}
        </button>
      </div>

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("appraisalPrice")} <span className="text-rose-400">*</span>
          </label>
          <MoneyInput
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={price === "" ? "" : price}
            onChange={(raw) => setPrice(raw === "" ? "" : Number(raw))}
          />
        </div>

        <div className="space-y-1.5 sm:col-span-2">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("appraisalReason")} <span className="text-rose-400">*</span>
          </label>
          <textarea
            className="min-h-16 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            placeholder={t("appraisalReasonPlaceholder")}
          />
        </div>
      </div>

      <div className="flex items-center justify-between gap-3 mt-4">
        <Link
          href={"/admin/accounting/appraisals" as Route}
          className="text-xs text-[var(--mg-accent-start)] hover:underline"
        >
          {t("manageAppraisalsLink")}
        </Link>
        <button
          type="button"
          className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
          disabled={!canSubmit || appraisalMutation.isPending}
          onClick={() => appraisalMutation.mutate()}
        >
          {appraisalMutation.isPending ? tc("saving") : t("saveAppraisal")}
        </button>
      </div>
    </div>
  );
}
