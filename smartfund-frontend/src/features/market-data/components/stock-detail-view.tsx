"use client";

import Link from "next/link";
import type { Route } from "next";
import { useTranslations } from "next-intl";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft } from "lucide-react";
import { useSession } from "next-auth/react";
import { LoadingOutlined } from "@ant-design/icons";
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
import { listMarketSymbols, type MarketSymbolConfig } from "@/lib/api/market-data";

function formatDateTime(value?: string | null) {
  if (!value) return "-";
  const ts = new Date(value).getTime();
  if (Number.isNaN(ts)) return "-";
  return new Date(value).toLocaleString();
}

type StockDetailViewProps = {
  symbol: string;
  backHref: string;
  translationNamespace?: "AdminMarket" | "MarketBoard";
  /** Show regenerate control on the AI analysis card (admin market pages). */
  showAdminAnalysisActions?: boolean;
};

export function StockDetailView({
  symbol,
  backHref,
  translationNamespace = "MarketBoard",
  showAdminAnalysisActions = false,
}: StockDetailViewProps) {
  const t = useTranslations(translationNamespace);
  const { data: session } = useSession();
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
  const recommendationsLoading =
    recommendationQuery.isLoading || recommendationQuery.isFetching;
  const recommendationHistoryLoading =
    recommendationHistoryQuery.isLoading || recommendationHistoryQuery.isFetching;

  return (
    <section className="space-y-6">
      <div className="flex flex-col gap-4">
        <Link
          href={backHref as Route}
          className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors w-fit"
        >
          <ArrowLeft className="w-4 h-4" />
          {t("backToMarket")}
        </Link>

        <div className="flex flex-col md:flex-row md:items-end justify-between gap-4">
          <div className="space-y-1">
            <h1 className="text-3xl font-bold text-[var(--mg-text-primary)] tracking-tight">
              {symbol}
            </h1>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              {quote ? quote.currency : "—"} {t("realTimeQuote")}
            </p>
            <p className="text-xs text-[var(--mg-text-muted)]">
              {symbolConfig?.providerName || t("noProviderMetadata")}
              {symbolConfig?.pollingTier ? ` | tier ${symbolConfig.pollingTier}` : ""}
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
                {quote.isPriceOverridden ? ` | ${t("override")}` : ""}
              </div>
            </div>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 xl:grid-cols-4 gap-4">
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            {t("symbolProfile")}
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("status")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {symbolConfig?.isActive ? t("active") : t("inactive")}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("pollingTier")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {symbolConfig?.pollingTier ?? "default"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("providerName")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {symbolConfig?.providerName || "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("created")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatDateTime(symbolConfig?.createdAt)}
              </span>
            </div>
          </div>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            {t("quoteSnapshot")}
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("bidAsk")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.bid?.toFixed(2) ?? "-"} / {quote?.ask?.toFixed(2) ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("volume")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.volume != null ? quote.volume.toLocaleString() : "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("providerTs")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatDateTime(quote?.providerTsUtc ?? quote?.tsUtc)}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("sequence")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.sequence ?? "-"}
              </span>
            </div>
          </div>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            {t("priceMovement")}
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("previous")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.previousLastPrice?.toFixed(2) ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("change")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.change?.toFixed(2) ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("changePercent")}</span>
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
          </div>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            {t("marketContext")}
          </p>
          <div className="mt-3 space-y-2 text-sm">
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("currency")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.currency ?? "N/A"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("provider")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {quote?.provider ?? "-"}
              </span>
            </div>
            <div className="flex justify-between gap-3">
              <span className="text-[var(--mg-text-muted)]">{t("lastUpdate")}</span>
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatDateTime(quote?.tsUtc)}
              </span>
            </div>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        <div className="xl:col-span-2 space-y-6">
          {(recommendationsLoading || recommendationHistoryLoading) && (
            <div className="flex items-center gap-2 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-[11px] text-[var(--mg-text-muted)]">
              <LoadingOutlined className="text-[var(--mg-accent-start)]" />
              <span>
                {recommendationsLoading
                  ? "Loading AI recommendation data..."
                  : "Loading recommendation history..."}
              </span>
            </div>
          )}
          {recommendationQuery.data && <RecommendationsPanel data={recommendationQuery.data} />}
          {recommendationHistoryQuery.data && (
            <RecommendationHistoryTable
              items={recommendationHistoryQuery.data.history}
              compact
            />
          )}
          <PriceHistoryChart symbol={symbol} />
          <AIAnalysisReport
            symbol={symbol}
            isAdmin={showAdminAnalysisActions}
          />
          <KeyMetricsPanel symbol={symbol} />
        </div>

        <div className="xl:col-span-1 space-y-6">
          <CompanyNews symbol={symbol} />
        </div>
      </div>
    </section>
  );
}
