"use client";

import { SECTOR_HEATMAP_CELLS } from "@/features/market-intelligence/sector-heatmap-static";

function cellTone(pct: number): string {
  if (pct > 1.5) return "bg-emerald-600/85 text-white";
  if (pct > 0.1) return "bg-emerald-500/30 text-emerald-900 dark:text-emerald-100";
  if (pct < -1.5) return "bg-rose-800/90 text-rose-50";
  if (pct < -0.1) return "bg-rose-500/30 text-rose-900 dark:text-rose-100";
  return "bg-[var(--mg-border-ghost)]/55 text-[var(--mg-text-secondary)]";
}

export function SectorHeatmap() {
  return (
    <div className="mg-card space-y-4">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.15em]">
            Sector performance
          </p>
          <p className="text-xs text-[var(--mg-text-secondary)]">Static snapshot (config until live sector feed).</p>
        </div>
      </div>
      <div className="grid grid-cols-4 grid-rows-3 gap-2 min-h-[220px]">
        {SECTOR_HEATMAP_CELLS.map((c) => (
          <div
            key={c.id}
            className={`rounded-lg px-3 py-2 flex flex-col justify-between min-h-[52px] ${cellTone(c.changePercent)} ${c.gridClass}`}
          >
            <span className="text-[10px] font-bold uppercase tracking-wider opacity-90">{c.label}</span>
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
