import type { MarketQuote, MarketSymbolConfig } from "@/lib/api/market-data";

export type InventoryRow = {
  symbol: string;
  isActive: boolean;
  pollingTier?: string | null;
  providerName?: string | null;
  createdAt: string;
  quote?: MarketQuote;
};

export type BoardSortKey =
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

export type BoardSortState = {
  key: BoardSortKey;
  direction: "asc" | "desc";
};

export type QuoteFlashState = "up" | "down";

export const BOARD_COLUMNS: Array<{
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

export function formatCurrency(value?: number | null) {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return value.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 4,
  });
}

export function formatSignedPercent(value?: number | null) {
  if (value === undefined || value === null || Number.isNaN(value)) return "-";
  return `${value >= 0 ? "+" : ""}${value.toFixed(2)}%`;
}

export function formatAge(tsUtc?: string | null) {
  if (!tsUtc) return "-";
  const ts = new Date(tsUtc).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

export function downloadWatchlistCsv(rows: { symbol: string; quote?: MarketQuote }[]) {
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

export function compareNullableNumbers(a?: number | null, b?: number | null) {
  if (a == null && b == null) return 0;
  if (a == null) return 1;
  if (b == null) return -1;
  return a - b;
}

export function compareNullableStrings(a?: string | null, b?: string | null) {
  if (!a && !b) return 0;
  if (!a) return 1;
  if (!b) return -1;
  return a.localeCompare(b);
}

export function getBoardSortValue(row: InventoryRow, key: BoardSortKey) {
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

export function buildInventorySourceRows(
  registryRows: MarketSymbolConfig[],
  benchmarkSymbols: string[],
  watchlistSymbols: string[],
): MarketSymbolConfig[] {
  if (registryRows.length > 0) return registryRows;

  const fallbackRows = new Map<string, MarketSymbolConfig>();
  const createdAt = new Date().toISOString();

  for (const symbol of benchmarkSymbols) {
    const normalized = symbol.trim().toUpperCase();
    if (!normalized || fallbackRows.has(normalized)) continue;
    fallbackRows.set(normalized, {
      symbol: normalized,
      isActive: true,
      pollingTier: "benchmark",
      providerName: "fallback",
      createdAt,
    });
  }

  for (const symbol of watchlistSymbols) {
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
}
