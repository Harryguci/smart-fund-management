"use client";

import * as React from "react";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { BrainCircuit } from "lucide-react";
import { listMarketSymbols, type MarketSymbolConfig } from "@/lib/api/market-data";
import { useBatchRecommendations } from "@/features/ai-intelligence/queries/use-price-forecast";

function formatMoney(value?: number) {
  if (value == null || Number.isNaN(value)) return "—";
  return value.toLocaleString(undefined, {
    style: "currency",
    currency: "USD",
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

export function InvestorAiOutlookCard() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const symbolsQuery = useQuery<MarketSymbolConfig[]>({
    queryKey: ["investor", "market-symbols", "recommendations"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken),
    staleTime: 5 * 60 * 1000,
  });

  const selectedSymbols = React.useMemo(() => {
    const inventory = symbolsQuery.data ?? [];
    return inventory
      .filter((item) => item.isActive)
      .slice(0, 4)
      .map((item) => item.symbol.trim().toUpperCase());
  }, [symbolsQuery.data]);

  const recommendationsQuery = useBatchRecommendations(
    selectedSymbols,
    selectedSymbols.length > 0,
  );

  return (
    <div className="mg-card">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-2xl bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]">
          <BrainCircuit className="h-5 w-5" />
        </div>
        <div>
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">
            AI market outlook
          </h3>
          <p className="text-xs text-[var(--mg-text-muted)]">
            Current model recommendations across tracked symbols.
          </p>
        </div>
      </div>

      <div className="mt-5 space-y-3">
        {(symbolsQuery.isLoading || recommendationsQuery.isLoading) && (
          <div className="space-y-2">
            {[0, 1, 2].map((idx) => (
              <div key={idx} className="h-16 animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
            ))}
          </div>
        )}

        {(symbolsQuery.isError || recommendationsQuery.isError) && (
          <div className="rounded-2xl border border-rose-500/20 bg-rose-500/10 px-4 py-3 text-xs text-rose-300">
            Failed to load AI recommendations.
          </div>
        )}

        {!symbolsQuery.isLoading &&
          !recommendationsQuery.isLoading &&
          !symbolsQuery.isError &&
          !recommendationsQuery.isError &&
          (recommendationsQuery.data ?? []).map((item) => (
            <div
              key={item.symbol}
              className="rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface-hover)] px-4 py-3"
            >
              <div className="flex items-start justify-between gap-3">
                <div>
                  <div className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {item.symbol}
                  </div>
                  <div className="mt-1 line-clamp-2 text-xs text-[var(--mg-text-secondary)]">
                    {item.reasoning}
                  </div>
                </div>
                <span
                  className={`inline-flex rounded-full px-2.5 py-1 text-[10px] font-bold ${
                    item.recommendation.includes("BUY")
                      ? "bg-emerald-500/15 text-emerald-300"
                      : item.recommendation.includes("SELL")
                        ? "bg-rose-500/15 text-rose-300"
                        : "bg-amber-500/15 text-amber-300"
                  }`}
                >
                  {item.recommendation}
                </span>
              </div>
              <div className="mt-3 grid grid-cols-3 gap-3 text-[11px]">
                <div>
                  <div className="text-[var(--mg-text-muted)]">Target</div>
                  <div className="font-semibold text-[var(--mg-text-primary)]">
                    {formatMoney(item.targetPrice)}
                  </div>
                </div>
                <div>
                  <div className="text-[var(--mg-text-muted)]">Take profit</div>
                  <div className="font-semibold text-[var(--mg-text-primary)]">
                    {formatMoney(item.takeProfit)}
                  </div>
                </div>
                <div>
                  <div className="text-[var(--mg-text-muted)]">Confidence</div>
                  <div className="font-semibold text-[var(--mg-text-primary)]">
                    {Math.round(item.confidence * 100)}%
                  </div>
                </div>
              </div>
            </div>
          ))}
      </div>
    </div>
  );
}
