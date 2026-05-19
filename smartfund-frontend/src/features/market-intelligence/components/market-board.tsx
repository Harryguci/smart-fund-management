"use client";

import * as React from "react";
import Link from "next/link";
import type { Route } from "next";
import { useTranslations } from "next-intl";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getBenchmarkConfig,
  listMarketSymbols,
  upsertMarketSymbol,
  type BenchmarkConfig,
  type MarketQuote,
} from "@/lib/api/market-data";
import { useWatchlist } from "@/features/market-data/watchlist/use-watchlist";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import { SymbolAutocompleteInput } from "@/features/market-data/components/symbol-autocomplete-input";
import {
  BOARD_COLUMNS,
  buildInventorySourceRows,
  compareNullableNumbers,
  compareNullableStrings,
  downloadWatchlistCsv,
  formatAge,
  formatCurrency,
  formatSignedPercent,
  getBoardSortValue,
  type BoardSortKey,
  type BoardSortState,
  type InventoryRow,
  type QuoteFlashState,
} from "@/features/market-intelligence/lib/market-board-utils";

export type MarketBoardProps = {
  symbolDetailBasePath: string;
  initialWatchlist?: string[];
  variant?: "admin" | "investor";
  showTopMovers?: boolean;
  showRegistryMode?: boolean;
  showExport?: boolean;
  className?: string;
};

const DEFAULT_WATCHLIST = ["FPT", "MWG", "VIC"];

export function MarketBoard({
  symbolDetailBasePath,
  initialWatchlist = DEFAULT_WATCHLIST,
  variant = "investor",
  showTopMovers = true,
  showRegistryMode = false,
  showExport = false,
  className,
}: MarketBoardProps) {
  const t = useTranslations("MarketBoard");
  const tAdmin = useTranslations("AdminMarket");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const isAdmin = variant === "admin";

  const symbolHref = React.useCallback(
    (symbol: string) => `${symbolDetailBasePath}/${symbol}` as Route,
    [symbolDetailBasePath],
  );

  const normalizeSymbol = React.useCallback(
    (value?: string | null) => value?.trim().toUpperCase() ?? "",
    [],
  );

  const { symbols, addSymbol, removeSymbol } = useWatchlist(initialWatchlist);

  const symbolsInventoryQuery = useQuery({
    queryKey: ["market-data", "symbols", "inventory"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken),
    staleTime: 60_000,
  });

  const benchmarkInventoryQuery = useQuery<BenchmarkConfig[]>({
    queryKey: ["market-data", "benchmarks", "inventory"],
    queryFn: () => getBenchmarkConfig(accessToken!),
    enabled: Boolean(accessToken),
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

  const [addOpen, setAddOpen] = React.useState(false);
  const [addInput, setAddInput] = React.useState("");
  const [addError, setAddError] = React.useState<string | null>(null);
  const [addBusy, setAddBusy] = React.useState(false);
  const [boardMode, setBoardMode] = React.useState<"table" | "registry">("table");
  const [boardSearch, setBoardSearch] = React.useState("");
  const [boardDensity, setBoardDensity] = React.useState<"compact" | "comfortable">("compact");
  const [boardSort, setBoardSort] = React.useState<BoardSortState>({
    key: "changePercent",
    direction: "desc",
  });
  const [moverMode, setMoverMode] = React.useState<"gainers" | "losers" | "volume">("gainers");
  const [quoteFlashMap, setQuoteFlashMap] = React.useState<Record<string, QuoteFlashState>>({});
  const previousQuotesRef = React.useRef<Map<string, MarketQuote>>(new Map());
  const flashTimeoutsRef = React.useRef<Map<string, ReturnType<typeof setTimeout>>>(new Map());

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
      return item.symbol.includes(query) || provider.includes(query) || tier.includes(query);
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
          return (
            Math.abs(right.quote?.changePercent ?? 0) - Math.abs(left.quote?.changePercent ?? 0)
          );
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
        if (existingTimeout) clearTimeout(existingTimeout);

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
      if (isAdmin) {
        await symbolsInventoryQuery.refetch();
      }
      await inventoryQuotesQuery.refetch();
    } catch {
      setAddError(isAdmin ? tAdmin("registerSymbolFailed") : t("registerSymbolFailed"));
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

  const renderQuoteTable = () => (
    <div className="overflow-x-auto">
      <div className="flex items-center justify-between gap-3 border-b border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]/55 px-5 py-2.5 text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
        <span>{t("symbolsOnBoard", { count: sortedBoardRows.length })}</span>
        <span>
          {t("sortLabel", { key: boardSort.key, direction: boardSort.direction === "asc" ? "↑" : "↓" })}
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
                      {activeSort ? (boardSort.direction === "asc" ? "↑" : "↓") : "↕"}
                    </span>
                  </button>
                </th>
              );
            })}
            <th className="px-3 py-3 text-right font-bold">{t("actions")}</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-[var(--mg-border)]">
          {sortedBoardRows.map((item) => {
            const quote = item.quote;
            const changePct = quote?.changePercent;
            const change = quote?.change;
            const spread =
              quote?.bid != null && quote?.ask != null ? quote.ask - quote.bid : null;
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
                    href={symbolHref(item.symbol)}
                    className="font-black text-[var(--mg-text-primary)] text-sm mg-data hover:text-[var(--mg-accent-start)] transition-colors hover:underline"
                  >
                    {item.symbol}
                  </Link>
                  <div className="mt-1 text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">
                    {item.pollingTier || "default"} {item.isActive ? "• live" : "• paused"}
                  </div>
                </td>
                <td
                  className={`px-3 ${rowPaddingClass} text-right font-semibold text-[var(--mg-text-primary)] mg-data`}
                >
                  <span
                    className={`inline-flex min-w-[5.75rem] justify-end rounded px-1.5 py-1 transition-all duration-700 ${flashPriceClass}`}
                  >
                    {formatCurrency(quote?.lastPrice)}
                  </span>
                </td>
                <td
                  className={`px-3 ${rowPaddingClass} text-right font-semibold ${positive ? "text-emerald-300" : "text-rose-300"}`}
                >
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
                      {item.isActive ? t("active") : t("inactive")}
                    </span>
                    <span className="text-[10px] text-[var(--mg-text-muted)]">
                      {quote?.isPriceOverridden ? t("override") : t("live")}
                    </span>
                  </div>
                </td>
                <td className={`px-3 ${rowPaddingClass} text-right`}>
                  <button
                    type="button"
                    onClick={() => removeSymbol(item.symbol)}
                    className="text-[10px] text-[var(--mg-text-muted)] hover:text-rose-400 transition-colors"
                  >
                    {t("remove")}
                  </button>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );

  return (
    <div className={className}>
      {showExport && (
        <div className="mb-3 flex justify-end">
          <button
            type="button"
            onClick={exportCsv}
            className="px-4 py-2 rounded-md border border-[var(--mg-border-strong)] text-xs font-bold uppercase tracking-wider text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
          >
            {tAdmin("exportReport")}
          </button>
        </div>
      )}

      {showTopMovers && (
        <div className="mg-card mb-6">
          <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
            <div>
              <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                {t("topMovers")}
              </p>
              <p className="mt-1 text-[11px] text-[var(--mg-text-secondary)]">{t("topMoversHint")}</p>
            </div>
            <div className="inline-flex rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-1">
              {(["gainers", "losers", "volume"] as const).map((mode) => (
                <button
                  key={mode}
                  type="button"
                  onClick={() => setMoverMode(mode)}
                  className={`rounded px-3 py-1.5 text-[10px] font-bold uppercase tracking-wider transition-colors ${
                    moverMode === mode
                      ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)]"
                      : "text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                  }`}
                >
                  {mode === "gainers" ? t("moverGainers") : mode === "losers" ? t("moverLosers") : t("moverVolume")}
                </button>
              ))}
            </div>
          </div>
          {moverRows.length === 0 ? (
            <div className="mt-4 rounded-xl border border-dashed border-[var(--mg-border)] px-4 py-5 text-sm text-[var(--mg-text-muted)]">
              {t("noMoverData")}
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
                    href={symbolHref(item.symbol)}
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
                          {quote?.provider ?? item.providerName ?? t("unknownProvider")}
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
                  </Link>
                );
              })}
            </div>
          )}
        </div>
      )}

      <div className="mg-card p-0 overflow-hidden">
        <div className="bg-[var(--mg-border-ghost)]/40 px-5 py-3 border-b border-[var(--mg-border)] flex items-center justify-between gap-3 flex-wrap">
          <div>
            <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
              {t("marketBoard")}
            </span>
            <p className="text-[11px] text-[var(--mg-text-secondary)] mt-1">{t("marketBoardHint")}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {boardMode === "table" && (
              <button
                type="button"
                onClick={() => setAddOpen(true)}
                className="rounded-md border border-[var(--mg-border-strong)] px-3 py-2 text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
              >
                {t("add")}
              </button>
            )}
            <input
              value={boardSearch}
              onChange={(e) => setBoardSearch(e.target.value)}
              placeholder={t("searchPlaceholder")}
              className="w-44 rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-[11px] text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)]"
            />
            {showRegistryMode && (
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
                  {t("quoteTable")}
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
                  {t("registry")}
                </button>
              </div>
            )}
          </div>
        </div>

        {symbolsInventoryQuery.isLoading || benchmarkInventoryQuery.isLoading ? (
          <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">{t("loadingInventory")}</div>
        ) : boardMode === "table" && symbols.length === 0 ? (
          <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">{t("emptyWatchlist")}</div>
        ) : boardMode === "table" && sortedBoardRows.length === 0 ? (
          <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">{t("noBoardMatches")}</div>
        ) : boardMode === "registry" && filteredInventoryRows.length === 0 ? (
          <div className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">
            {symbolsInventoryQuery.isError || benchmarkInventoryQuery.isError
              ? t("inventoryLoadError")
              : t("noRegistryMatches")}
          </div>
        ) : boardMode === "table" ? (
          renderQuoteTable()
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-xs">
              <thead className="sticky top-0 z-10 bg-[var(--mg-bg)]/95 backdrop-blur supports-[backdrop-filter]:bg-[var(--mg-bg)]/80">
                <tr className="text-[10px] uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                  <th className="px-5 py-3 text-left font-bold">Symbol</th>
                  <th className="px-3 py-3 text-left font-bold">Status</th>
                  <th className="px-3 py-3 text-right font-bold">Last</th>
                  <th className="px-3 py-3 text-right font-bold">Chg %</th>
                  <th className="px-3 py-3 text-right font-bold">Volume</th>
                  <th className="px-3 py-3 text-right font-bold">Age</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border)]">
                {sortedInventoryRows.map((item) => {
                  const quote = item.quote;
                  const changePct = quote?.changePercent;
                  return (
                    <tr
                      key={item.symbol}
                      className="text-[11px] text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)]/35 transition-colors"
                    >
                      <td className="px-5 py-4">
                        <Link
                          href={symbolHref(item.symbol)}
                          className="font-black text-[var(--mg-text-primary)] text-sm mg-data hover:text-[var(--mg-accent-start)] hover:underline"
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
                          {item.isActive ? t("active") : t("inactive")}
                        </span>
                      </td>
                      <td className="px-3 py-4 text-right font-semibold text-[var(--mg-text-primary)] mg-data">
                        {formatCurrency(quote?.lastPrice)}
                      </td>
                      <td className="px-3 py-4 text-right">
                        {formatSignedPercent(changePct)}
                      </td>
                      <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                        {quote?.volume != null ? quote.volume.toLocaleString() : "-"}
                      </td>
                      <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                        {formatAge(quote?.tsUtc)}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {addOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4">
          <div className="w-full max-w-md mg-card space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
                {isAdmin ? tAdmin("modalTitle") : t("addInstrument")}
              </h3>
              <button
                type="button"
                onClick={() => setAddOpen(false)}
                className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] text-lg leading-none"
              >
                ×
              </button>
            </div>
            <form onSubmit={handleAddInstrument} className="space-y-3">
              <label className="block space-y-1">
                <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase">
                  {isAdmin ? tAdmin("symbolLabel") : t("symbolLabel")}
                </span>
                <SymbolAutocompleteInput
                  value={addInput}
                  onChange={setAddInput}
                  placeholder={isAdmin ? tAdmin("symbolPlaceholder") : "e.g. FPT"}
                  className="w-full rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
                  noResultsLabel={t("noSymbolMatches")}
                />
              </label>
              {addError && <p className="text-xs text-rose-400">{addError}</p>}
              <button
                type="submit"
                disabled={addBusy}
                className="w-full py-2 rounded-md bg-[var(--mg-accent-start)] text-black text-xs font-bold uppercase disabled:opacity-50"
              >
                {addBusy
                  ? isAdmin
                    ? tAdmin("registering")
                    : t("adding")
                  : isAdmin
                    ? tAdmin("registerAndAdd")
                    : t("addToWatchlist")}
              </button>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
