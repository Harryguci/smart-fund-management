"use client";

import * as React from "react";
import { useParams, useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { PriceHistoryChart } from "@/features/market-data/components/stock-detail/PriceHistoryChart";
import { CompanyNews } from "@/features/market-data/components/stock-detail/CompanyNews";
import { KeyMetricsPanel } from "@/features/market-data/components/stock-detail/KeyMetricsPanel";
import { AIAnalysisReport } from "@/features/market-data/components/stock-detail/AIAnalysisReport";
import { ForecastInsightPanel } from "@/features/market-data/components/stock-detail/ForecastInsightPanel";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import { ArrowLeft } from "lucide-react";

export default function StockDetailPage() {
  const params = useParams();
  const router = useRouter();
  const t = useTranslations("AdminMarket");

  const symbol = (params?.symbol as string)?.toUpperCase();
  const { data: quotes } = useMarketQuotesBatch({
    symbols: [symbol],
    refetchIntervalMs: 10_000,
  });
  const quote = quotes?.[0];

  if (!symbol) return null;

  return (
    <section className="space-y-6">
      {/* Header */}
      <div className="flex flex-col gap-4">
        <button
          onClick={() => router.back()}
          className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors w-fit"
        >
          <ArrowLeft className="w-4 h-4" />
          {t("backToMarket", { defaultValue: "Back to Market" })}
        </button>

        <div className="flex flex-col md:flex-row md:items-end justify-between gap-4">
          <div className="space-y-1">
            <h1 className="text-3xl font-bold text-[var(--mg-text-primary)] tracking-tight">
              {symbol}
            </h1>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              {quote ? quote.currency : "Currency N/A"} •{" "}
              {t("realTimeQuote", { defaultValue: "Real-time Data" })}
            </p>
          </div>

          {quote && (
            <div className="text-right">
              <div className="text-2xl font-bold text-[var(--mg-text-primary)]">
                {quote.lastPrice?.toFixed(2)}
              </div>
              <div
                className={`text-sm font-semibold flex items-center justify-end gap-1 ${
                  (quote.changePercent ?? 0) >= 0
                    ? "text-[var(--mg-accent-start)]"
                    : "text-rose-400"
                }`}
              >
                {(quote.changePercent ?? 0) >= 0 ? "+" : ""}
                {quote.changePercent?.toFixed(2)}%
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Main Content Grid */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        <div className="xl:col-span-2 space-y-6">
          <PriceHistoryChart symbol={symbol} />
          <ForecastInsightPanel symbol={symbol} />
          <AIAnalysisReport symbol={symbol} />
          <KeyMetricsPanel symbol={symbol} />
        </div>

        <div className="xl:col-span-1 space-y-6">
          <CompanyNews symbol={symbol} />
        </div>
      </div>
    </section>
  );
}
