"use client";

import * as React from "react";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { usePermissions } from "@/lib/auth/permissions";
import { listMarketSymbols, upsertMarketSymbol, type MarketQuote } from "@/lib/api/market-data";
import { useWatchlist } from "@/features/market-data/watchlist/use-watchlist";
import { BenchmarkStrip } from "@/features/market-intelligence/components/benchmark-strip";
import { IntelligenceWatchlistTable } from "@/features/market-intelligence/components/watchlist-table";
import { SectorHeatmap } from "@/features/market-intelligence/components/sector-heatmap";
import { PriceOverridePanel } from "@/features/market-intelligence/components/price-override-panel";
import { SentimentRail } from "@/features/market-intelligence/components/sentiment-rail";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import { ThemeToggle } from "@/components/theme-toggle";

function downloadWatchlistCsv(rows: { symbol: string; quote?: MarketQuote }[]) {
  const header = ["symbol", "lastPrice", "changePercent", "currency", "tsUtc"];
  const lines = [
    header.join(","),
    ...rows.map((r) => {
      const q = r.quote;
      return [
        r.symbol,
        q?.lastPrice ?? "",
        q?.changePercent ?? "",
        q?.currency ?? "",
        q?.tsUtc ?? "",
      ].join(",");
    }),
  ];
  const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = `market-watchlist-${new Date().toISOString().slice(0, 10)}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}

export default function AdminMarketIntelligencePage() {
  const { hasPermission, isLoading: permLoading } = usePermissions();
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const canMarket = hasPermission("SmartFund.Portfolio.Market");
  const canOverride = hasPermission("SmartFund.Portfolio.Market.PriceOverride");

  const { symbols, addSymbol, removeSymbol } = useWatchlist(["AAPL", "IVV", "MSFT"]);
  const quotesQuery = useMarketQuotesBatch({ symbols, refetchIntervalMs: 8_000 });

  const symbolsInventoryQuery = useQuery({
    queryKey: ["market-data", "symbols", "inventory"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken) && canMarket,
    staleTime: 60_000,
  });

  const [addOpen, setAddOpen] = React.useState(false);
  const [addInput, setAddInput] = React.useState("");
  const [addError, setAddError] = React.useState<string | null>(null);
  const [addBusy, setAddBusy] = React.useState(false);

  const activeAssets =
    symbolsInventoryQuery.data?.filter((s) => s.isActive).length ?? symbols.length;

  const handleAddInstrument = async (e: React.FormEvent) => {
    e.preventDefault();
    setAddError(null);
    const sym = addInput.trim().toUpperCase();
    if (!sym) return;
    if (!accessToken) {
      setAddError("Sign in required.");
      return;
    }
    setAddBusy(true);
    try {
      await upsertMarketSymbol({ symbol: sym, isActive: true }, accessToken);
      addSymbol(sym);
      setAddInput("");
      setAddOpen(false);
      await symbolsInventoryQuery.refetch();
      await quotesQuery.refetch();
    } catch {
      setAddError("Could not register symbol. Check gateway and MarketDataService.");
    } finally {
      setAddBusy(false);
    }
  };

  const exportCsv = () => {
    const rows = symbols.map((s) => ({
      symbol: s,
      quote: quotesQuery.data?.find((q) => q.symbol === s),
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
        <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">Market Intelligence</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          You do not have permission to view market data (SmartFund.Portfolio.Market).
        </p>
      </section>
    );
  }

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="space-y-1">
          <p className="text-[10px] font-bold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
            Intelligence terminal
          </p>
          <h2 className="text-2xl font-bold text-[var(--mg-text-primary)] tracking-tight">Market Intelligence</h2>
          <p className="text-sm text-[var(--mg-text-secondary)] max-w-xl">
            Benchmarks, watchlist, sector lens, and sentiment — wired to MarketDataService and Sentiment APIs.
          </p>
          <p className="text-xs text-[var(--mg-text-muted)]">
            Active assets (registered):{" "}
            <span className="font-bold text-[var(--mg-text-primary)]">{symbolsInventoryQuery.isLoading ? "…" : activeAssets}</span>
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <ThemeToggle />
          <button
            type="button"
            onClick={exportCsv}
            className="px-4 py-2 rounded-md border border-[var(--mg-border-strong)] text-xs font-bold uppercase tracking-wider text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
          >
            Export report
          </button>
          <button
            type="button"
            onClick={() => setAddOpen(true)}
            className="px-4 py-2 rounded-md bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)] text-xs font-bold uppercase tracking-wider hover:opacity-95 transition-opacity border border-transparent"
          >
            + Add instrument
          </button>
        </div>
      </div>

      <BenchmarkStrip />

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        <div className="xl:col-span-2 space-y-6">
          <IntelligenceWatchlistTable symbols={symbols} onRemoveSymbol={removeSymbol} />
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <SectorHeatmap />
            {canOverride ? (
              <PriceOverridePanel />
            ) : (
              <div className="mg-card flex items-center justify-center min-h-[200px] p-6 text-center">
                <p className="text-sm text-[var(--mg-text-muted)]">
                  Internal price overrides require{" "}
                  <span className="font-mono text-[var(--mg-text-secondary)]">SmartFund.Portfolio.Market.PriceOverride</span>
                  .
                </p>
              </div>
            )}
          </div>
        </div>
        <div className="xl:col-span-1">
          <SentimentRail />
        </div>
      </div>

      {addOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4">
          <div className="w-full max-w-md mg-card space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">Add instrument</h3>
              <button
                type="button"
                onClick={() => setAddOpen(false)}
                className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] text-lg leading-none transition-colors"
              >
                ×
              </button>
            </div>
            <form onSubmit={handleAddInstrument} className="space-y-3">
              <label className="block space-y-1">
                <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase">Symbol</span>
                <input
                  value={addInput}
                  onChange={(e) => setAddInput(e.target.value)}
                  placeholder="e.g. NVDA"
                  className="w-full rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] px-3 py-2 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)]"
                />
              </label>
              {addError && <p className="text-xs text-rose-400">{addError}</p>}
              <button
                type="submit"
                disabled={addBusy}
                className="w-full py-2 rounded-md bg-[var(--mg-accent-start)] text-black text-xs font-bold uppercase disabled:opacity-50"
              >
                {addBusy ? "Registering…" : "Register & add to watchlist"}
              </button>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}
