import * as React from "react";
import { useTranslations } from "next-intl";
import { useMarketQuotesBatch } from "../../queries/use-market-quotes-batch";

interface KeyMetricsPanelProps {
  symbol: string;
}

export function KeyMetricsPanel({ symbol }: KeyMetricsPanelProps) {
  const t = useTranslations("AdminMarket");
  const { data: quotes } = useMarketQuotesBatch({ symbols: [symbol], refetchIntervalMs: 10_000 });
  const quote = quotes?.[0];

  const metrics = [
    { label: t("lastPrice", { defaultValue: "Last Price" }), value: quote?.lastPrice?.toFixed(2) ?? "N/A" },
    { label: t("change", { defaultValue: "Change" }), value: quote?.change != null ? `${quote.change >= 0 ? "+" : ""}${quote.change.toFixed(2)}` : "N/A" },
    { label: t("changePercent", { defaultValue: "Change %" }), value: quote?.changePercent != null ? `${quote.changePercent >= 0 ? "+" : ""}${quote.changePercent.toFixed(2)}%` : "N/A" },
    { label: t("volume", { defaultValue: "Volume" }), value: quote?.volume != null ? (quote.volume / 1000000).toFixed(2) + "M" : "N/A" },
    { label: t("bidAsk", { defaultValue: "Bid / Ask" }), value: quote?.bid != null || quote?.ask != null ? `${quote?.bid?.toFixed(2) ?? "-"} / ${quote?.ask?.toFixed(2) ?? "-"}` : "N/A" },
    { label: t("currency", { defaultValue: "Currency" }), value: quote?.currency || "N/A" },
    { label: t("provider", { defaultValue: "Provider" }), value: quote?.provider || "N/A" },
    { label: t("sequence", { defaultValue: "Sequence" }), value: quote?.sequence != null ? String(quote.sequence) : "N/A" },
    { label: t("providerTsUtc", { defaultValue: "Provider TS" }), value: quote?.providerTsUtc ?? quote?.tsUtc ? new Date(quote.providerTsUtc ?? quote.tsUtc).toLocaleString() : "N/A" },
    { label: t("override", { defaultValue: "Override" }), value: quote?.isPriceOverridden ? "Yes" : "No" },
  ];

  return (
    <div className="w-full mg-card p-4 flex flex-col gap-4">
      <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
        {t("keyMetricsTitle", { defaultValue: "Key Metrics" })}
      </h3>
      <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
        {metrics.map((m, idx) => (
          <div key={idx} className="flex flex-col gap-1 p-3 rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]">
            <span className="text-[10px] uppercase text-[var(--mg-text-muted)] font-semibold">{m.label}</span>
            <span className={`text-base font-bold ${
              m.label === t("change", { defaultValue: "Change" }) 
                ? (quote?.changePercent ?? 0) >= 0 ? "text-[var(--mg-accent-start)]" : "text-rose-400"
                : "text-[var(--mg-text-primary)]"
            }`}>
              {m.value}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
