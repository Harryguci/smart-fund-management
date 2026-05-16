"use client";

import * as React from "react";
import Link from "next/link";
import { useTranslations } from "next-intl";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { usePermissions } from "@/lib/auth/permissions";
import {
  getBenchmarkConfig,
  listMarketSymbols,
  upsertMarketSymbol,
  type BenchmarkConfig,
  type MarketQuote,
  type MarketSymbolConfig,
} from "@/lib/api/market-data";
import { useWatchlist } from "@/features/market-data/watchlist/use-watchlist";
import { BenchmarkStrip } from "@/features/market-intelligence/components/benchmark-strip";
import { SectorHeatmap } from "@/features/market-intelligence/components/sector-heatmap";
import { PriceOverridePanel } from "@/features/market-intelligence/components/price-override-panel";
import { SentimentRail } from "@/features/market-intelligence/components/sentiment-rail";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";

function formatCurrency(value?: number | null) {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return value.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 4,
  });
}

function formatSignedPercent(value?: number | null) {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return `${value >= 0 ? "+" : ""}${value.toFixed(2)}%`;
}

function formatAge(tsUtc?: string | null) {
  if (!tsUtc) return "-";
  const ts = new Date(tsUtc).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

function downloadWatchlistCsv(rows: { symbol: string; quote?: MarketQuote }[]) {
  const header = [
    "symbol",
    "lastPrice",
    "change",
    "changePercent",
    "bid",
    "ask",
    "volume",
    "currency",
    "provider",
    "tsUtc",
  ];
  const lines = [
    header.join(","),
    ...rows.map((r) => {
      const q = r.quote;
      return [
        r.symbol,
        q?.lastPrice ?? "",
        q?.change ?? "",
        q?.changePercent ?? "",
        q?.bid ?? "",
        q?.ask ?? "",
        q?.volume ?? "",
        q?.currency ?? "",
        q?.provider ?? "",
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

type InventoryRow = {
  symbol: string;
  isActive: boolean;
  pollingTier?: string | null;
  providerName?: string | null;
  createdAt: string;
  quote?: MarketQuote;
};

type BoardSortKey =
  | "symbol"
  | "last"
  | "change"
  | "changePercent"
  | "bid"
  | "ask"
  | "spread"
  | "volume"
  | "provider"
  | "sequence"
  | "age"
  | "status";

type BoardSortState = {
  key: BoardSortKey;
  direction: "asc" | "desc";
};

type QuoteFlashState = "up" | "down";

function compareNullableNumbers(a?: number | null, b?: number | null) {
  if (a == null && b == null) return 0;
  if (a == null) return 1;
  if (b == null) return -1;
  return a - b;
}

function compareNullableStrings(a?: string | null, b?: string | null) {
  if (!a && !b) return 0;
  if (!a) return 1;
  if (!b) return -1;
  return a.localeCompare(b);
}

function getBoardSortValue(row: InventoryRow, key: BoardSortKey) {
  switch (key) {
    case "symbol":
      return row.symbol;
    case "last":
      return row.quote?.lastPrice ?? null;
    case "change":
      return row.quote?.change ?? null;
    case "changePercent":
      return row.quote?.changePercent ?? null;
    case "bid":
      return row.quote?.bid ?? null;
    case "ask":
      return row.quote?.ask ?? null;
    case "spread":
      return row.quote?.bid != null && row.quote?.ask != null
        ? row.quote.ask - row.quote.bid
        : null;
    case "volume":
      return row.quote?.volume ?? null;
    case "provider":
      return row.quote?.provider ?? row.providerName ?? null;
    case "sequence":
      return row.quote?.sequence ?? null;
    case "age":
      return row.quote?.tsUtc ? Date.now() - new Date(row.quote.tsUtc).getTime() : null;
    case "status":
      return row.isActive ? 0 : 1;
    default:
      return row.symbol;
  }
}

const BOARD_COLUMNS: Array<{
  key: BoardSortKey;
  label: string;
  align: "left" | "right";
  className: string;
}> = [
  { key: "symbol", label: "Symbol", align: "left", className: "px-5 py-3" },
  { key: "last", label: "Last", align: "right", className: "px-3 py-3" },
  { key: "change", label: "Chg", align: "right", className: "px-3 py-3" },
  { key: "changePercent", label: "Chg %", align: "right", className: "px-3 py-3" },
  { key: "bid", label: "Bid", align: "right", className: "px-3 py-3" },
  { key: "ask", label: "Ask", align: "right", className: "px-3 py-3" },
  { key: "spread", label: "Spread", align: "right", className: "px-3 py-3" },
  { key: "volume", label: "Volume", align: "right", className: "px-3 py-3" },
  { key: "provider", label: "Provider", align: "left", className: "px-3 py-3" },
  { key: "sequence", label: "Seq", align: "right", className: "px-3 py-3" },
  { key: "age", label: "Age", align: "right", className: "px-3 py-3" },
  { key: "status", label: "Status", align: "right", className: "px-5 py-3" },
];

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

  const { symbols, addSymbol, removeSymbol } = useWatchlist([
    "FPT",
    "MWG",
    "VIC",
  ]);
  const symbolsInventoryQuery = useQuery({
    queryKey: ["market-data", "symbols", "inventory"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken) && canMarket,
    staleTime: 60_000,
  });

  const benchmarkInventoryQuery = useQuery<BenchmarkConfig[]>({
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
    const entries = (inventoryQuotesQuery.data ?? []).map((q) => [
      normalizeSymbol(q.symbol),
      q,
    ] as const);
    return new Map(entries);
  }, [inventoryQuotesQuery.data, normalizeSymbol]);

  const [addOpen, setAddOpen] = React.useState(false);
  const [addInput, setAddInput] = React.useState("");
  const [addError, setAddError] = React.useState<string | null>(null);
  const [addBusy, setAddBusy] = React.useState(false);
  const [boardMode, setBoardMode] = React.useState<"table" | "registry">("table");
  const [boardSearch, setBoardSearch] = React.useState("");
  const [boardDensity, setBoardDensity] = React.useState<"compact" | "comfortable">(
    "compact",
  );
  const [boardSort, setBoardSort] = React.useState<BoardSortState>({
    key: "changePercent",
    direction: "desc",
  });
  const [moverMode, setMoverMode] = React.useState<"gainers" | "losers" | "volume">(
    "gainers",
  );
  const [quoteFlashMap, setQuoteFlashMap] = React.useState<Record<string, QuoteFlashState>>({});
  const previousQuotesRef = React.useRef<Map<string, MarketQuote>>(new Map());
  const flashTimeoutsRef = React.useRef<Map<string, ReturnType<typeof setTimeout>>>(
    new Map(),
  );

  const inventorySourceRows = React.useMemo<MarketSymbolConfig[]>(() => {
    const registryRows = symbolsInventoryQuery.data ?? [];
    if (registryRows.length > 0) return registryRows;

    const fallbackRows = new Map<string, MarketSymbolConfig>();
    const createdAt = new Date().toISOString();

    for (const benchmark of benchmarkInventoryQuery.data ?? []) {
      const symbol = benchmark.symbol.trim().toUpperCase();
      if (!symbol || fallbackRows.has(symbol)) continue;
      fallbackRows.set(symbol, {
        symbol,
        isActive: true,
        pollingTier: "benchmark",
        providerName: "fallback",
        createdAt,
      });
    }

    for (const symbol of symbols) {
      const normalized = symbol.trim().toUpperCase();
      if (!normalized || fallbackRows.has(normalized)) continue;
      fallbackRows.set(normalized, {
        symbol: normalized,
        isActive: true,
        pollingTier: "watchlist",
        providerName: "fallback",
        createdAt,
      });
    }

    return Array.from(fallbackRows.values());
  }, [benchmarkInventoryQuery.data, symbols, symbolsInventoryQuery.data]);

  const activeAssets = inventorySourceRows.filter((s) => s.isActive).length;
  const inventoryCount = inventorySourceRows.length;
  const quoteCoverage = inventoryQuotesQuery.data?.length ?? 0;
  const overriddenQuotes =
    inventoryQuotesQuery.data?.filter((q) => q.isPriceOverridden).length ?? 0;

  const inventoryRows = React.useMemo<InventoryRow[]>(() => {
    return [...inventorySourceRows]
      .sort((a, b) => {
        if (a.isActive !== b.isActive) return a.isActive ? -1 : 1;
        return a.symbol.localeCompare(b.symbol);
      })
      .map((item) => {
        const symbol = item.symbol.trim().toUpperCase();
        return {
          ...item,
          symbol,
          quote: inventoryQuoteMap.get(symbol),
        };
      });
  }, [inventoryQuoteMap, inventorySourceRows]);

  const filteredInventoryRows = React.useMemo(() => {
    const query = boardSearch.trim().toUpperCase();
    if (!query) return inventoryRows;
    return inventoryRows.filter((item) => {
      const provider = item.providerName?.toUpperCase() ?? "";
      const tier = item.pollingTier?.toUpperCase() ?? "";
      return (
        item.symbol.includes(query) ||
        provider.includes(query) ||
        tier.includes(query)
      );
    });
  }, [boardSearch, inventoryRows]);

  const sortedInventoryRows = React.useMemo(() => {
    return [...filteredInventoryRows].sort((left, right) => {
      const leftValue = getBoardSortValue(left, boardSort.key);
      const rightValue = getBoardSortValue(right, boardSort.key);

      let result = 0;
      if (typeof leftValue === "number" || typeof rightValue === "number") {
        result = compareNullableNumbers(
          typeof leftValue === "number" ? leftValue : null,
          typeof rightValue === "number" ? rightValue : null,
        );
      } else {
        result = compareNullableStrings(
          typeof leftValue === "string" ? leftValue : null,
          typeof rightValue === "string" ? rightValue : null,
        );
      }

      if (result === 0) {
        result = left.symbol.localeCompare(right.symbol);
      }

      return boardSort.direction === "asc" ? result : -result;
    });
  }, [boardSort, filteredInventoryRows]);

  const boardSymbolSet = React.useMemo(
    () => new Set(symbols.map((s) => normalizeSymbol(s)).filter(Boolean)),
    [normalizeSymbol, symbols],
  );

  const sortedBoardRows = React.useMemo(
    () => sortedInventoryRows.filter((row) => boardSymbolSet.has(row.symbol)),
    [boardSymbolSet, sortedInventoryRows],
  );

  const moverRows = React.useMemo(() => {
    const ranked = [...inventoryRows].filter((row) => row.quote?.changePercent != null);

    if (moverMode === "volume") {
      return ranked
        .sort((left, right) => {
          const volumeDiff = (right.quote?.volume ?? 0) - (left.quote?.volume ?? 0);
          if (volumeDiff !== 0) return volumeDiff;
          return Math.abs(right.quote?.changePercent ?? 0) - Math.abs(left.quote?.changePercent ?? 0);
        })
        .slice(0, 6);
    }

    const direction = moverMode === "gainers" ? -1 : 1;
    return ranked
      .filter((row) =>
        moverMode === "gainers"
          ? (row.quote?.changePercent ?? 0) >= 0
          : (row.quote?.changePercent ?? 0) <= 0,
      )
      .sort((left, right) => {
        const leftPct = left.quote?.changePercent ?? 0;
        const rightPct = right.quote?.changePercent ?? 0;
        const pctDiff = Math.abs(rightPct) - Math.abs(leftPct);
        if (pctDiff !== 0) return pctDiff * direction;
        return (right.quote?.volume ?? 0) - (left.quote?.volume ?? 0);
      })
      .slice(0, 6);
  }, [inventoryRows, moverMode]);

  const rowPaddingClass = boardDensity === "compact" ? "py-2.5" : "py-3.5";
  const firstColumnPaddingClass =
    boardDensity === "compact" ? "px-5 py-2.5" : "px-5 py-3.5";

  React.useEffect(() => {
    const previousQuotes = previousQuotesRef.current;
    const activeSymbols = new Set<string>();

    for (const row of inventoryRows) {
      const quote = row.quote;
      if (!quote) continue;

      activeSymbols.add(row.symbol);
      const previous = previousQuotes.get(row.symbol);
      if (previous && previous.lastPrice !== quote.lastPrice) {
        const flashState: QuoteFlashState =
          quote.lastPrice > previous.lastPrice ? "up" : "down";
        setQuoteFlashMap((current) => ({ ...current, [row.symbol]: flashState }));

        const existingTimeout = flashTimeoutsRef.current.get(row.symbol);
        if (existingTimeout) {
          clearTimeout(existingTimeout);
        }

        const timeoutId = setTimeout(() => {
          setQuoteFlashMap((current) => {
            const next = { ...current };
            delete next[row.symbol];
            return next;
          });
          flashTimeoutsRef.current.delete(row.symbol);
        }, 1600);

        flashTimeoutsRef.current.set(row.symbol, timeoutId);
      }

      previousQuotes.set(row.symbol, quote);
    }

    for (const symbol of Array.from(previousQuotes.keys())) {
      if (!activeSymbols.has(symbol)) {
        previousQuotes.delete(symbol);
      }
    }
  }, [inventoryRows]);

  React.useEffect(() => {
    return () => {
      for (const timeoutId of flashTimeoutsRef.current.values()) {
        clearTimeout(timeoutId);
      }
      flashTimeoutsRef.current.clear();
    };
  }, []);

  const handleBoardSort = (key: BoardSortKey) => {
    setBoardSort((current) =>
      current.key === key
        ? { key, direction: current.direction === "asc" ? "desc" : "asc" }
        : { key, direction: key === "symbol" || key === "provider" ? "asc" : "desc" },
    );
  };

  const handleAddInstrument = async (e: React.FormEvent) => {
    e.preventDefault();
    setAddError(null);
    const sym = addInput.trim().toUpperCase();
    if (!sym) return;
    if (!accessToken) {
      setAddError(t("signInRequired"));
      return;
    }
    setAddBusy(true);
    try {
      await upsertMarketSymbol({ symbol: sym, isActive: true }, accessToken);
      addSymbol(sym);
      setAddInput("");
      setAddOpen(false);
      await symbolsInventoryQuery.refetch();
      await inventoryQuotesQuery.refetch();
    } catch {
      setAddError(t("registerSymbolFailed"));
    } finally {
      setAddBusy(false);
    }
  };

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
        <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">
          {t("noPermissionTitle")}
        </h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {t("noPermissionBody")}
        </p>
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
          <h2 className="text-2xl font-bold text-[var(--mg-text-primary)] tracking-tight">
            {t("title")}
          </h2>
          <p className="text-sm text-[var(--mg-text-secondary)] max-w-xl">
            {t("subtitle")}
          </p>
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
          <button
            type="button"
            onClick={() => setAddOpen(true)}
            className="px-4 py-2 rounded-md bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)] text-xs font-bold uppercase tracking-wider hover:opacity-95 transition-opacity border border-transparent"
          >
            {t("addInstrument")}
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
          <p className="mt-1 text-[11px] text-[var(--mg-text-muted)]">
            Symbols currently configured in MarketDataService.
          </p>
        </div>
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Active symbols
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {symbolsInventoryQuery.isLoading ? "..." : activeAssets}
          </p>
          <p className="mt-1 text-[11px] text-[var(--mg-text-muted)]">
            Symbols currently marked active for polling.
          </p>
        </div>
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Quote coverage
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {inventoryQuotesQuery.isLoading ? "..." : quoteCoverage}
          </p>
          <p className="mt-1 text-[11px] text-[var(--mg-text-muted)]">
            Latest quotes returned for configured symbols.
          </p>
        </div>
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Price overrides
          </p>
          <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {inventoryQuotesQuery.isLoading ? "..." : overriddenQuotes}
          </p>
          <p className="mt-1 text-[11px] text-[var(--mg-text-muted)]">
            Quotes currently marked as manually overridden.
          </p>
        </div>
      </div>

      <BenchmarkStrip />

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        <div className="xl:col-span-2 space-y-6">
          <div className="mg-card">
            <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
              <div>
                <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                  Top movers
                </p>
                <p className="mt-1 text-[11px] text-[var(--mg-text-secondary)]">
                  Separate views for gainers, losers, and volume leaders across the configured market universe.
                </p>
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <div className="inline-flex rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-1">
                  <button
                    type="button"
                    onClick={() => setMoverMode("gainers")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      moverMode === "gainers"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Gainers
                  </button>
                  <button
                    type="button"
                    onClick={() => setMoverMode("losers")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      moverMode === "losers"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Losers
                  </button>
                  <button
                    type="button"
                    onClick={() => setMoverMode("volume")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      moverMode === "volume"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Volume
                  </button>
                </div>
                <p className="text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                  Refreshed with live quote polling
                </p>
              </div>
            </div>
            {moverRows.length === 0 ? (
              <div className="mt-4 rounded-xl border border-dashed border-[var(--mg-border)] px-4 py-5 text-sm text-[var(--mg-text-muted)]">
                No mover data available yet.
              </div>
            ) : (
              <div className="mt-4 grid grid-cols-1 gap-3 md:grid-cols-2 2xl:grid-cols-3">
                {moverRows.map((item) => {
                  const quote = item.quote;
                  const positive = (quote?.changePercent ?? 0) >= 0;
                  const flashState = quoteFlashMap[item.symbol];
                  return (
                    <Link
                      key={item.symbol}
                      href={`/admin/market/${item.symbol}`}
                      className={`rounded-xl border px-4 py-3 transition-colors ${
                        flashState === "up"
                          ? "border-emerald-500/35 bg-emerald-500/10"
                          : flashState === "down"
                            ? "border-rose-500/35 bg-rose-500/10"
                            : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/40 hover:bg-[var(--mg-border-ghost)]/35"
                      }`}
                    >
                      <div className="flex items-start justify-between gap-3">
                        <div>
                          <p className="text-sm font-black text-[var(--mg-text-primary)] mg-data">
                            {item.symbol}
                          </p>
                          <p className="mt-1 text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            {quote?.provider ?? item.providerName ?? "Unknown provider"}
                          </p>
                        </div>
                        <span
                          className={`inline-flex rounded-full px-2 py-0.5 text-[10px] font-bold ${
                            positive
                              ? "bg-emerald-500/15 text-emerald-300"
                              : "bg-rose-500/15 text-rose-300"
                          }`}
                        >
                          {formatSignedPercent(quote?.changePercent)}
                        </span>
                      </div>
                      <div className="mt-4 grid grid-cols-3 gap-3 text-[11px]">
                        <div>
                          <p className="text-[10px] uppercase tracking-wide text-[var(--mg-text-muted)]">
                            Last
                          </p>
                          <p className="mt-1 font-semibold text-[var(--mg-text-primary)] mg-data">
                            {formatCurrency(quote?.lastPrice)}
                          </p>
                        </div>
                        <div>
                          <p className="text-[10px] uppercase tracking-wide text-[var(--mg-text-muted)]">
                            Change
                          </p>
                          <p className={`mt-1 font-semibold ${positive ? "text-emerald-300" : "text-rose-300"}`}>
                            {formatCurrency(quote?.change)}
                          </p>
                        </div>
                        <div>
                          <p className="text-[10px] uppercase tracking-wide text-[var(--mg-text-muted)]">
                            Volume
                          </p>
                          <p className="mt-1 font-semibold text-[var(--mg-text-primary)] mg-data">
                            {quote?.volume != null ? quote.volume.toLocaleString() : "-"}
                          </p>
                        </div>
                      </div>
                      <div className="mt-4 flex items-center justify-between gap-3 text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                        <span>{item.isActive ? "Live" : "Paused"}</span>
                        <span>Age {formatAge(quote?.tsUtc)}</span>
                      </div>
                    </Link>
                  );
                })}
              </div>
            )}
          </div>

          <div className="mg-card p-0 overflow-hidden">
            <div className="bg-[var(--mg-border-ghost)]/40 px-5 py-3 border-b border-[var(--mg-border)] flex items-center justify-between gap-3">
              <div>
                <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                  Market board
                </span>
                <p className="text-[11px] text-[var(--mg-text-secondary)] mt-1">
                  Quote table shows your board watchlist. Registry lists all symbols configured in MarketDataService.
                </p>
              </div>
              <div className="flex flex-wrap items-center gap-2">
                {boardMode === "table" ? (
                  <button
                    type="button"
                    onClick={() => setAddOpen(true)}
                    className="rounded-md border border-[var(--mg-border-strong)] px-3 py-2 text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
                  >
                    Add
                  </button>
                ) : null}
                <input
                  value={boardSearch}
                  onChange={(e) => setBoardSearch(e.target.value)}
                  placeholder="Search symbol / provider"
                  className="w-44 rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-[11px] text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)]"
                />
                <div className="inline-flex rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-1">
                  <button
                    type="button"
                    onClick={() => setBoardMode("table")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      boardMode === "table"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Quote table
                  </button>
                  <button
                    type="button"
                    onClick={() => setBoardMode("registry")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      boardMode === "registry"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Registry
                  </button>
                </div>
                <div className="inline-flex rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-1">
                  <button
                    type="button"
                    onClick={() => setBoardDensity("compact")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      boardDensity === "compact"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Compact
                  </button>
                  <button
                    type="button"
                    onClick={() => setBoardDensity("comfortable")}
                    className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                      boardDensity === "comfortable"
                        ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                        : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                    }`}
                  >
                    Comfortable
                  </button>
                </div>
              </div>
            </div>
            {symbolsInventoryQuery.isLoading || benchmarkInventoryQuery.isLoading ? (
              <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">
                Loading symbol inventory...
              </div>
            ) : boardMode === "table" && symbols.length === 0 ? (
              <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">
                Add instruments to populate the board. Use Add instrument above or the Add button in this panel.
              </div>
            ) : boardMode === "table" && sortedBoardRows.length === 0 ? (
              <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">
                No board symbols match the current filter.
              </div>
            ) : boardMode === "registry" && filteredInventoryRows.length === 0 ? (
              <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">
                {symbolsInventoryQuery.isError || benchmarkInventoryQuery.isError
                  ? "Symbol inventory could not be loaded from MarketDataService."
                  : "No symbols match the current filter."}
              </div>
            ) : boardMode === "table" ? (
              <div className="overflow-x-auto">
                <div className="flex items-center justify-between gap-3 border-b border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/55 px-5 py-2.5 text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                  <span>{sortedBoardRows.length} symbols on board</span>
                  <span>
                    Sort {boardSort.key} {boardSort.direction === "asc" ? "↑" : "↓"}
                  </span>
                </div>
                <table className="min-w-full text-xs">
                  <thead className="sticky top-0 z-10 bg-[var(--mg-bg)]/95 backdrop-blur supports-[backdrop-filter]:bg-[var(--mg-bg)]/80">
                    <tr className="text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {BOARD_COLUMNS.map((column) => {
                        const activeSort = boardSort.key === column.key;
                        return (
                          <th key={column.key} className={column.className}>
                            <button
                              type="button"
                              onClick={() => handleBoardSort(column.key)}
                              className={`inline-flex items-center gap-1 font-bold ${
                                column.align === "right" ? "w-full justify-end" : ""
                              } ${activeSort ? "text-[var(--mg-text-primary)]" : ""}`}
                            >
                              <span>{column.label}</span>
                              <span className={activeSort ? "text-[var(--mg-accent-start)]" : ""}>
                                {activeSort
                                  ? boardSort.direction === "asc"
                                    ? "↑"
                                    : "↓"
                                  : "↕"}
                              </span>
                            </button>
                          </th>
                        );
                      })}
                      <th className="px-3 py-3 text-right font-bold">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[var(--mg-border)]">
                    {sortedBoardRows.map((item) => {
                      const quote = item.quote;
                      const changePct = quote?.changePercent;
                      const change = quote?.change;
                      const spread =
                        quote?.bid != null && quote?.ask != null
                          ? quote.ask - quote.bid
                          : null;
                      const positive = (changePct ?? 0) >= 0;
                      const flashState = quoteFlashMap[item.symbol];
                      const flashRowClass =
                        flashState === "up"
                          ? "bg-emerald-500/10"
                          : flashState === "down"
                            ? "bg-rose-500/10"
                            : "";
                      const flashPriceClass =
                        flashState === "up"
                          ? "bg-emerald-500/18 text-emerald-100 shadow-[inset_0_0_0_1px_rgba(16,185,129,0.28)]"
                          : flashState === "down"
                            ? "bg-rose-500/18 text-rose-100 shadow-[inset_0_0_0_1px_rgba(244,63,94,0.28)]"
                            : "";

                      return (
                        <tr
                          key={item.symbol}
                          className={`text-[11px] text-[var(--mg-text-secondary)] odd:bg-[var(--mg-bg-subtle)]/15 hover:bg-[var(--mg-border-ghost)]/35 transition-colors duration-700 ${flashRowClass}`}
                        >
                          <td
                            className={`sticky left-0 z-[1] bg-[var(--mg-bg)] transition-colors duration-700 ${firstColumnPaddingClass} ${
                              flashState === "up"
                                ? "bg-emerald-500/8"
                                : flashState === "down"
                                  ? "bg-rose-500/8"
                                  : ""
                            }`}
                          >
                            <Link
                              href={`/admin/market/${item.symbol}`}
                              className="font-black text-[var(--mg-text-primary)] text-sm mg-data hover:text-[var(--mg-accent-start)] transition-colors hover:underline"
                            >
                              {item.symbol}
                            </Link>
                            <div className="mt-1 text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">
                              {item.pollingTier || "default"} {item.isActive ? "• live" : "• paused"}
                            </div>
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right font-semibold text-[var(--mg-text-primary)] mg-data`}>
                            <span
                              className={`inline-flex min-w-[5.75rem] justify-end rounded px-1.5 py-1 transition-all duration-700 ${flashPriceClass}`}
                            >
                              {formatCurrency(quote?.lastPrice)}
                            </span>
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right font-semibold ${positive ? "text-emerald-300" : "text-rose-300"}`}>
                            {formatCurrency(change)}
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right`}>
                            {changePct == null ? (
                              "-"
                            ) : (
                              <span
                                className={`inline-flex rounded-full px-2 py-0.5 text-[10px] font-bold ${
                                  positive
                                    ? "bg-emerald-500/15 text-emerald-300"
                                    : "bg-rose-500/15 text-rose-300"
                                }`}
                              >
                                {formatSignedPercent(changePct)}
                              </span>
                            )}
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right text-[var(--mg-text-primary)]`}>
                            {formatCurrency(quote?.bid)}
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right text-[var(--mg-text-primary)]`}>
                            {formatCurrency(quote?.ask)}
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right text-[var(--mg-text-muted)]`}>
                            {formatCurrency(spread)}
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right text-[var(--mg-text-primary)] mg-data`}>
                            {quote?.volume != null ? quote.volume.toLocaleString() : "-"}
                          </td>
                          <td className={`px-3 ${rowPaddingClass}`}>
                            <div className="flex flex-col">
                              <span className="text-[var(--mg-text-primary)]">
                                {quote?.provider ?? item.providerName ?? "-"}
                              </span>
                              <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                                {quote?.providerTsUtc ?? quote?.tsUtc
                                  ? new Date(quote.providerTsUtc ?? quote.tsUtc).toLocaleTimeString()
                                  : "-"}
                              </span>
                            </div>
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right text-[var(--mg-text-muted)]`}>
                            {quote?.sequence ?? "-"}
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right text-[var(--mg-text-muted)]`}>
                            {formatAge(quote?.tsUtc)}
                          </td>
                          <td className={`px-5 ${rowPaddingClass} text-right`}>
                            <div className="flex flex-col items-end gap-1">
                              <span
                                className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                                  item.isActive
                                    ? "bg-emerald-500/15 text-emerald-300"
                                    : "bg-slate-500/15 text-slate-300"
                                }`}
                              >
                                {item.isActive ? "Active" : "Inactive"}
                              </span>
                              <span className="text-[10px] text-[var(--mg-text-muted)]">
                                {quote?.isPriceOverridden ? "Override" : "Live"}
                              </span>
                            </div>
                          </td>
                          <td className={`px-3 ${rowPaddingClass} text-right`}>
                            <button
                              type="button"
                              onClick={() => removeSymbol(item.symbol)}
                              className="text-[10px] text-[var(--mg-text-muted)] hover:text-rose-400 transition-colors"
                            >
                              Remove
                            </button>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="min-w-full text-xs">
                  <thead className="sticky top-0 z-10 bg-[var(--mg-bg)]/95 backdrop-blur supports-[backdrop-filter]:bg-[var(--mg-bg)]/80">
                    <tr className="text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      <th className="px-5 py-3 text-left font-bold">Symbol</th>
                      <th className="px-3 py-3 text-left font-bold">Status</th>
                      <th className="px-3 py-3 text-left font-bold">Tier</th>
                      <th className="px-3 py-3 text-left font-bold">Provider</th>
                      <th className="px-3 py-3 text-right font-bold">Last</th>
                      <th className="px-3 py-3 text-right font-bold">Change</th>
                      <th className="px-3 py-3 text-right font-bold">Bid / Ask</th>
                      <th className="px-3 py-3 text-right font-bold">Volume</th>
                      <th className="px-3 py-3 text-right font-bold">Age</th>
                      <th className="px-5 py-3 text-right font-bold">Created</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[var(--mg-border)]">
                    {sortedInventoryRows.map((item) => {
                      const quote = item.quote;
                      const changePct = quote?.changePercent;
                      const change = quote?.change;
                      const spread =
                        quote?.bid != null && quote?.ask != null
                          ? quote.ask - quote.bid
                          : null;

                      return (
                        <tr
                          key={item.symbol}
                          className="text-[11px] text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)]/35 transition-colors"
                        >
                          <td className="px-5 py-4">
                            <Link
                              href={`/admin/market/${item.symbol}`}
                              className="font-black text-[var(--mg-text-primary)] text-sm mg-data hover:text-[var(--mg-accent-start)] transition-colors hover:underline"
                            >
                              {item.symbol}
                            </Link>
                          </td>
                          <td className="px-3 py-4">
                            <span
                              className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                                item.isActive
                                  ? "bg-emerald-500/15 text-emerald-300"
                                  : "bg-slate-500/15 text-slate-300"
                              }`}
                            >
                              {item.isActive ? "Active" : "Inactive"}
                            </span>
                          </td>
                          <td className="px-3 py-4 text-[var(--mg-text-muted)]">
                            {item.pollingTier || "default"}
                          </td>
                          <td className="px-3 py-4 text-[var(--mg-text-muted)]">
                            {item.providerName || "-"}
                          </td>
                          <td className="px-3 py-4 text-right font-semibold text-[var(--mg-text-primary)] mg-data">
                            {formatCurrency(quote?.lastPrice)}
                          </td>
                          <td className="px-3 py-4 text-right">
                            {changePct === undefined || changePct === null ? (
                              "-"
                            ) : (
                              <div className="flex flex-col items-end">
                                <span
                                  className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                                    (changePct ?? 0) >= 0
                                      ? "bg-emerald-500/15 text-emerald-300"
                                      : "bg-rose-500/15 text-rose-300"
                                  }`}
                                >
                                  {formatSignedPercent(changePct)}
                                </span>
                                <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                                  {formatCurrency(change)}
                                </span>
                              </div>
                            )}
                          </td>
                          <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                            {quote?.bid != null || quote?.ask != null ? (
                              <div className="flex flex-col items-end">
                                <span className="font-mono text-[var(--mg-text-primary)]">
                                  {formatCurrency(quote?.bid)} / {formatCurrency(quote?.ask)}
                                </span>
                                <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                                  Spread {formatCurrency(spread)}
                                </span>
                              </div>
                            ) : (
                              "-"
                            )}
                          </td>
                          <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                            {quote?.volume != null ? quote.volume.toLocaleString() : "-"}
                          </td>
                          <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                            {formatAge(quote?.tsUtc)}
                          </td>
                          <td className="px-5 py-4 text-right text-[var(--mg-text-muted)]">
                            <div className="flex flex-col items-end">
                              <span>{new Date(item.createdAt).toLocaleDateString()}</span>
                              <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                                {quote?.provider ?? "-"}
                              </span>
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>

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

      {addOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4">
          <div className="w-full max-w-md mg-card space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
                {t("modalTitle")}
              </h3>
              <button
                type="button"
                onClick={() => setAddOpen(false)}
                className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] text-lg leading-none transition-colors"
              >
                x
              </button>
            </div>
            <form onSubmit={handleAddInstrument} className="space-y-3">
              <label className="block space-y-1">
                <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase">
                  {t("symbolLabel")}
                </span>
                <input
                  value={addInput}
                  onChange={(e) => setAddInput(e.target.value)}
                  placeholder={t("symbolPlaceholder")}
                  className="w-full rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] px-3 py-2 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)]"
                />
              </label>
              {addError && <p className="text-xs text-rose-400">{addError}</p>}
              <button
                type="submit"
                disabled={addBusy}
                className="w-full py-2 rounded-md bg-[var(--mg-accent-start)] text-black text-xs font-bold uppercase disabled:opacity-50"
              >
                {addBusy ? t("registering") : t("registerAndAdd")}
              </button>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}
