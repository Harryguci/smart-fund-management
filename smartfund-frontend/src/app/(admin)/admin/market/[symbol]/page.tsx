"use client";

import * as React from "react";
import { useParams, useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft } from "lucide-react";
import { useSession } from "next-auth/react";
import { PriceHistoryChart } from "@/features/market-data/components/stock-detail/PriceHistoryChart";
import { CompanyNews } from "@/features/market-data/components/stock-detail/CompanyNews";
import { KeyMetricsPanel } from "@/features/market-data/components/stock-detail/KeyMetricsPanel";
import { AIAnalysisReport } from "@/features/market-data/components/stock-detail/AIAnalysisReport";
import { RecommendationsPanel } from "@/features/ai-intelligence/components/recommendations-panel";
import { RecommendationHistoryTable } from "@/features/ai-intelligence/components/recommendation-history-table";
import {
  useRecommendationHistory,
  useRecommendations,
} from "@/features/ai-intelligence/queries/use-price-forecast";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import {
  listMarketSymbols,
  type MarketSymbolConfig,
} from "@/lib/api/market-data";

function formatDateTime(value?: string | null) {
  if (!value) return "-";
  const ts = new Date(value).getTime();
  if (Number.isNaN(ts)) return "-";
  return new Date(value).toLocaleString();
}

export default function StockDetailPage() {
  const params = useParams();
  const router = useRouter();
  const t = useTranslations("AdminMarket");
  const { data: session } = useSession();

  const symbol = (params?.symbol as string)?.toUpperCase();
  const accessToken = session?.accessToken as string | undefined;

  const { data: quotes } = useMarketQuotesBatch({
    symbols: [symbol],
    refetchIntervalMs: 10_000,
  });
  const quote = quotes?.[0];

  const { data: symbolInventory } = useQuery<MarketSymbolConfig[]>({
    queryKey: ["market-data", "symbols", "inventory", symbol],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken && symbol),
    staleTime: 60_000,
  });

  const symbolConfig = symbolInventory?.find(
    (item) => item.symbol.trim().toUpperCase() === symbol,
  );
  const recommendationQuery = useRecommendations(symbol);
  const recommendationHistoryQuery = useRecommendationHistory(symbol, 20);

  if (!symbol) return null;

  return (
    <section className="space-y-6">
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
              {quote ? quote.currency : "Currency N/A"} {" "}
              {t("realTimeQuote", { defaultValue: "Real-time Data" })}
            </p>
            <p className="text-xs text-[var(--mg-text-muted)]">
              {symbolConfig?.providerName || "No provider metadata"} {" "}
              {symbolConfig?.pollingTier ? `| tier ${symbolConfig.pollingTier}` : ""}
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
              <div className="mt-1 text-[11px] text-[var(--mg-text-muted)]">
                {quote.provider}
                {quote.isPriceOverridden ? " | overridden" : ""}
              </div>
            </div>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 xl:grid-cols-4 gap-4">
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Symbol profile
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Status</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {symbolConfig?.isActive ? "Active" : "Inactive"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Polling tier</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {symbolConfig?.pollingTier ?? "default"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Provider name</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {symbolConfig?.providerName || "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Created</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatDateTime(symbolConfig?.createdAt)}
              </span>
            </div>
          </div>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Quote snapshot
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Bid / Ask</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.bid?.toFixed(2) ?? "-"} / {quote?.ask?.toFixed(2) ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Volume</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.volume != null ? quote.volume.toLocaleString() : "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Provider TS</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatDateTime(quote?.providerTsUtc ?? quote?.tsUtc)}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Sequence</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.sequence ?? "-"}
              </span>
            </div>
          </div>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Price movement
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Previous</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.previousLastPrice?.toFixed(2) ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Change</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.change?.toFixed(2) ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Change %</span>
              <span
                className={`font-semibold ${
                  (quote?.changePercent ?? 0) >= 0
                    ? "text-[var(--mg-accent-start)]"
                    : "text-rose-400"
                }`}
              >
                {quote?.changePercent != null
                  ? `${quote.changePercent >= 0 ? "+" : ""}${quote.changePercent.toFixed(2)}%`
                  : "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Override</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.isPriceOverridden ? "Yes" : "No"}
              </span>
            </div>
          </div>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Market context
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Currency</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.currency ?? "N/A"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Provider</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.provider ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Last update</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatDateTime(quote?.tsUtc)}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">Age</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.tsUtc
                  ? `${Math.max(
                      0,
                      Math.floor((Date.now() - new Date(quote.tsUtc).getTime()) / 1000),
                    )}s`
                  : "-"}
              </span>
            </div>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        <div className="xl:col-span-2 space-y-6">
          {recommendationQuery.data && (
            <RecommendationsPanel data={recommendationQuery.data} />
          )}
          {recommendationHistoryQuery.data && (
            <RecommendationHistoryTable
              items={recommendationHistoryQuery.data.history}
              compact
            />
          )}
          <PriceHistoryChart symbol={symbol} />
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
