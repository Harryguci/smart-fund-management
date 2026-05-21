"use client";

import { useQuery } from "@tanstack/react-query";
import {
  SECTOR_HEATMAP_CELLS,
  SECTOR_SYMBOLS,
} from "@/features/market-intelligence/sector-heatmap-static";
import { fetchPublicLatestQuotesClient } from "@/lib/api/public-market-data";

function cellTone(pct: number): string {
  if (pct > 1.5) return "bg-emerald-600/85 text-white";
  if (pct > 0.1)
    return "bg-emerald-500/30 text-emerald-900 dark:text-emerald-100";
  if (pct < -1.5) return "bg-rose-800/90 text-rose-50";
  if (pct < -0.1) return "bg-rose-500/30 text-rose-900 dark:text-rose-100";
  return "bg-[var(--mg-border-ghost)]/55 text-[var(--mg-text-secondary)]";
}

const SECTOR_LABEL_VI: Record<string, string> = {
  tech: "Công nghệ",
  health: "Y tế",
  consum: "Tiêu dùng",
  fincl: "Tài chính",
  utils: "Tiện ích",
  energy: "Năng lượng",
  basic: "Nguyên vật liệu",
};

function computeSectorChange(
  sectorId: string,
  quotes: { symbol: string; changePercent?: number | null }[],
): number | null {
  const symbols = SECTOR_SYMBOLS[sectorId];
  if (!symbols?.length) return null;
  const matching = quotes.filter((q) =>
    symbols.includes(q.symbol.trim().toUpperCase()),
  );
  const valid = matching.filter((q) => q.changePercent != null);
  if (valid.length === 0) return null;
  return valid.reduce((acc, q) => acc + (q.changePercent ?? 0), 0) / valid.length;
}

export function PublicSectorHeatmap() {
  const allSymbols = [...new Set(Object.values(SECTOR_SYMBOLS).flat())];

  const quotesQuery = useQuery({
    queryKey: ["public", "market", "sector-quotes", allSymbols.sort().join(",")],
    queryFn: () => fetchPublicLatestQuotesClient(allSymbols),
    enabled: allSymbols.length > 0,
    staleTime: 60_000,
    refetchInterval: 60_000,
  });

  const quotes = quotesQuery.data ?? [];

  const sectorCells = SECTOR_HEATMAP_CELLS.map((cell) => {
    const livePct = computeSectorChange(cell.id, quotes);
    return {
      ...cell,
      label: SECTOR_LABEL_VI[cell.id] ?? cell.label,
      changePercent: livePct,
      isLive: livePct !== null,
    };
  });

  const liveCount = sectorCells.filter((c) => c.isLive).length;

  return (
    <div className="space-y-4 rounded-2xl border border-[var(--mg-border-ghost)] p-5 mg-card">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
            Hiệu suất theo ngành
          </p>
          <p className="mt-0.5 text-[11px] text-[var(--mg-text-secondary)]">
            {quotesQuery.isLoading
              ? "Đang tải…"
              : liveCount > 0
                ? `${liveCount}/${sectorCells.length} ngành từ dữ liệu thị trường trực tiếp`
                : "Chưa có báo giá cho các mã ngành"}
          </p>
        </div>
      </div>

      {quotesQuery.isError && (
        <p className="text-xs text-rose-600">Không tải được dữ liệu ngành.</p>
      )}

      <div className="grid min-h-[180px] grid-cols-4 grid-rows-3 gap-2">
        {sectorCells.map((c) => (
          <div
            key={c.id}
            className={`flex min-h-[48px] flex-col justify-between rounded-lg px-3 py-2 ${
              c.isLive && c.changePercent !== null
                ? cellTone(c.changePercent)
                : "bg-[var(--mg-border-ghost)]/55 text-[var(--mg-text-muted)]"
            } ${c.gridClass}`}
          >
            <span className="text-[10px] font-bold uppercase tracking-wider opacity-90">
              {c.label}
            </span>
            <span className="text-sm font-black tabular-nums mg-data">
              {c.isLive && c.changePercent !== null
                ? `${c.changePercent > 0 ? "+" : ""}${c.changePercent.toFixed(1)}%`
                : "—"}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
