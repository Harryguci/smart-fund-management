"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import {
  SECTOR_HEATMAP_CELLS,
  SECTOR_SYMBOLS,
} from "@/features/market-intelligence/sector-heatmap-static";
import { getLatestQuotes } from "@/lib/api/market-data";

function cellTone(pct: number): string {
  if (pct > 1.5) return "bg-emerald-600/85 text-white";
  if (pct > 0.1)
    return "bg-emerald-500/30 text-emerald-900 dark:text-emerald-100";
  if (pct < -1.5) return "bg-rose-800/90 text-rose-50";
  if (pct < -0.1) return "bg-rose-500/30 text-rose-900 dark:text-rose-100";
  return "bg-[var(--mg-border-ghost)]/55 text-[var(--mg-text-secondary)]";
}

/** Compute average changePercent for a sector's symbols from market quotes */
function computeSectorChange(
  sectorId: string,
  quotes: { symbol: string; changePercent?: number | null }[],
): number | null {
  const symbols = SECTOR_SYMBOLS[sectorId];
  if (!symbols || symbols.length === 0) return null;

  const matching = quotes.filter((q) =>
    symbols.includes(q.symbol.trim().toUpperCase()),
  );
  if (matching.length === 0) return null;

  const valid = matching.filter((q) => q.changePercent != null);
  if (valid.length === 0) return null;

  const sum = valid.reduce((acc, q) => acc + (q.changePercent ?? 0), 0);
  return sum / valid.length;
}

export function SectorHeatmap() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  // Collect all sector symbols into one deduplicated batch query
  const allSectorSymbols = [...new Set(Object.values(SECTOR_SYMBOLS).flat())];

  const quotesQuery = useQuery({
    queryKey: [
      "market-data",
      "quotes-batch",
      "sector-heatmap",
      ...allSectorSymbols.sort(),
    ],
    queryFn: () => getLatestQuotes(allSectorSymbols, accessToken!),
    enabled: Boolean(accessToken) && allSectorSymbols.length > 0,
    refetchInterval: 60_000,
    staleTime: 30_000,
  });

  const quotes = quotesQuery.data ?? [];

  // Compute sector performance from real data
  const sectorCells = SECTOR_HEATMAP_CELLS.map((cell) => {
    const livePct = computeSectorChange(cell.id, quotes);
    return {
      ...cell,
      changePercent: livePct ?? cell.changePercent,
      isLive: livePct !== null,
    };
  });

  const liveCount = sectorCells.filter((c) => c.isLive).length;
  const totalCount = sectorCells.length;
  const hasLiveData = liveCount > 0;

  return (
    <div className="mg-card space-y-4">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.15em]">
            Sector performance
          </p>
          <p className="text-xs text-[var(--mg-text-secondary)]">
            {hasLiveData
              ? `Live from ${liveCount}/${totalCount} sectors`
              : "Static snapshot (config until live sector feed)."}
          </p>
        </div>
        {hasLiveData && (
          <span className="text-[9px] font-bold uppercase tracking-wider px-2 py-0.5 rounded-full bg-emerald-500/15 text-emerald-300">
            Live
          </span>
        )}
      </div>
      <div className="grid grid-cols-4 grid-rows-3 gap-2 min-h-[220px]">
        {sectorCells.map((c) => (
          <div
            key={c.id}
            className={`rounded-lg px-3 py-2 flex flex-col justify-between min-h-[52px] ${cellTone(c.changePercent)} ${c.gridClass}`}
          >
            <span className="text-[10px] font-bold uppercase tracking-wider opacity-90">
              {c.label}
            </span>
            <span className="text-sm font-black mg-data tabular-nums">
              {c.changePercent > 0 ? "+" : ""}
              {c.changePercent.toFixed(1)}%
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
