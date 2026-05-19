"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { usePermissions } from "@/lib/auth/permissions";
import { getBenchmarkConfig, listMarketSymbols } from "@/lib/api/market-data";
import { useWatchlist } from "@/features/market-data/watchlist/use-watchlist";
import { BenchmarkStrip } from "@/features/market-intelligence/components/benchmark-strip";
import { SectorHeatmap } from "@/features/market-intelligence/components/sector-heatmap";
import { PriceOverridePanel } from "@/features/market-intelligence/components/price-override-panel";
import { SentimentRail } from "@/features/market-intelligence/components/sentiment-rail";
import { MarketBoard } from "@/features/market-intelligence/components/market-board";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import {
  buildInventorySourceRows,
  downloadWatchlistCsv,
} from "@/features/market-intelligence/lib/market-board-utils";

export default function AdminMarketIntelligencePage() {
  const t = useTranslations("AdminMarket");
  const { hasPermission, isLoading: permLoading } = usePermissions();
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const canMarket = hasPermission("SmartFund.Portfolio.Market");
  const canOverride = hasPermission("SmartFund.Portfolio.Market.PriceOverride");

  const normalizeSymbol = React.useCallback(
    (value?: string | null) => value?.trim().toUpperCase() ?? "",
    [],
  );

  const { symbols } = useWatchlist(["FPT", "MWG", "VIC"]);

  const symbolsInventoryQuery = useQuery({
    queryKey: ["market-data", "symbols", "inventory"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken) && canMarket,
    staleTime: 60_000,
  });

  const benchmarkInventoryQuery = useQuery({
    queryKey: ["market-data", "benchmarks", "inventory"],
    queryFn: () => getBenchmarkConfig(accessToken!),
    enabled: Boolean(accessToken) && canMarket,
    staleTime: 60_000,
  });

  const inventorySymbols = React.useMemo(() => {
    const registrySymbols = (symbolsInventoryQuery.data ?? [])
      .map((s) => s.symbol.trim().toUpperCase())
      .filter(Boolean);

    if (registrySymbols.length > 0) return registrySymbols;

    return (benchmarkInventoryQuery.data ?? [])
      .map((b) => b.symbol.trim().toUpperCase())
      .filter(Boolean);
  }, [benchmarkInventoryQuery.data, symbolsInventoryQuery.data]);

  const inventoryQuotesQuery = useMarketQuotesBatch({
    symbols: inventorySymbols,
    refetchIntervalMs: 12_000,
  });

  const inventoryQuoteMap = React.useMemo(() => {
    const entries = (inventoryQuotesQuery.data ?? []).map(
      (q) => [normalizeSymbol(q.symbol), q] as const,
    );
    return new Map(entries);
  }, [inventoryQuotesQuery.data, normalizeSymbol]);

  const benchmarkSymbols = React.useMemo(
    () =>
      (benchmarkInventoryQuery.data ?? [])
        .map((b) => b.symbol.trim().toUpperCase())
        .filter(Boolean),
    [benchmarkInventoryQuery.data],
  );

  const inventorySourceRows = React.useMemo(
    () => buildInventorySourceRows(symbolsInventoryQuery.data ?? [], benchmarkSymbols, symbols),
    [benchmarkSymbols, symbols, symbolsInventoryQuery.data],
  );

  const activeAssets = inventorySourceRows.filter((s) => s.isActive).length;
  const inventoryCount = inventorySourceRows.length;
  const quoteCoverage = inventoryQuotesQuery.data?.length ?? 0;
  const overriddenQuotes =
    inventoryQuotesQuery.data?.filter((q) => q.isPriceOverridden).length ?? 0;

  const exportCsv = () => {
    const rows = symbols.map((s) => ({
      symbol: s,
      quote: inventoryQuoteMap.get(normalizeSymbol(s)),
    }));
    downloadWatchlistCsv(rows);
  };

  if (permLoading) {
    return (
      <div className="flex items-center justify-center min-h-[40vh]">
        <div className="w-10 h-10 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
      </div>
    );
  }

  if (!canMarket) {
    return (
      <section className="space-y-4">
        <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">{t("noPermissionTitle")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("noPermissionBody")}</p>
      </section>
    );
  }

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="space-y-1">
          <p className="text-[10px] font-bold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
            {t("terminalLabel")}
          </p>
          <h2 className="text-2xl font-bold text-[var(--mg-text-primary)] tracking-tight">{t("title")}</h2>
          <p className="text-sm text-[var(--mg-text-secondary)] max-w-xl">{t("subtitle")}</p>
          <p className="text-xs text-[var(--mg-text-muted)]">
            {t("activeAssets")}{" "}
            <span className="font-bold text-[var(--mg-text-primary)]">
              {symbolsInventoryQuery.isLoading ? "..." : activeAssets}
            </span>
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={exportCsv}
            className="px-4 py-2 rounded-md border border-[var(--mg-border-strong)] text-xs font-bold uppercase tracking-wider text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
          >
            {t("exportReport")}
          </button>
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3">
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Registered symbols
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {symbolsInventoryQuery.isLoading ? "..." : inventoryCount}
          </p>
        </div>
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Active symbols
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {symbolsInventoryQuery.isLoading ? "..." : activeAssets}
          </p>
        </div>
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Quote coverage
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {inventoryQuotesQuery.isLoading ? "..." : quoteCoverage}
          </p>
        </div>
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Price overrides
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {inventoryQuotesQuery.isLoading ? "..." : overriddenQuotes}
          </p>
        </div>
      </div>

      <BenchmarkStrip />

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        <div className="xl:col-span-2 space-y-6">
          <MarketBoard
            variant="admin"
            symbolDetailBasePath="/admin/market"
            showTopMovers
            showRegistryMode
          />

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <SectorHeatmap />
            {canOverride ? (
              <PriceOverridePanel />
            ) : (
              <div className="mg-card flex items-center justify-center min-h-[200px] p-6 text-center">
                <p className="text-sm text-[var(--mg-text-muted)]">
                  {t("priceOverrideHint")}{" "}
                  <span className="font-mono text-[var(--mg-text-secondary)]">
                    SmartFund.Portfolio.Market.PriceOverride
                  </span>
                  {t("priceOverrideSuffix")}
                </p>
              </div>
            )}
          </div>
        </div>
        <div className="xl:col-span-1">
          <SentimentRail />
        </div>
      </div>
    </section>
  );
}
