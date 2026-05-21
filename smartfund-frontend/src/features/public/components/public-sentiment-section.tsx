"use client";

import * as React from "react";
import { useQueries } from "@tanstack/react-query";
import { TrendingUp } from "lucide-react";
import { PublicSentimentTile } from "@/features/public/components/public-sentiment-tile";
import { PUBLIC_LANDING_SENTIMENT_TICKERS } from "@/features/sentiment/default-symbols";
import { fetchPublicTickerSentimentClient } from "@/lib/api/public-sentiment";
import type { TickerSentimentResult } from "@/lib/api/sentiment";

const SENTIMENT_QUERY_PARAMS = { lookbackHours: 24, limit: 50 } as const;

type PublicSentimentSectionProps = {
  /** Server-prefetched live sentiment (no mock). */
  initialSentiment?: Record<string, TickerSentimentResult>;
};

export function PublicSentimentSection({
  initialSentiment = {},
}: PublicSentimentSectionProps) {
  const [selectedSymbol, setSelectedSymbol] = React.useState(
    PUBLIC_LANDING_SENTIMENT_TICKERS[0].symbol,
  );

  const queries = useQueries({
    queries: PUBLIC_LANDING_SENTIMENT_TICKERS.map(({ symbol }) => ({
      queryKey: ["public", "sentiment", symbol, SENTIMENT_QUERY_PARAMS],
      queryFn: () => fetchPublicTickerSentimentClient(symbol, SENTIMENT_QUERY_PARAMS),
      initialData: initialSentiment[symbol],
      staleTime: 60_000,
      retry: 2,
    })),
  });

  const isLoading = queries.some((q) => q.isLoading && q.data === undefined);
  const hasAnyData = queries.some((q) => q.data !== undefined);
  const allFailed = !isLoading && !hasAnyData;

  const bySymbol = React.useMemo(() => {
    const map = new Map<string, TickerSentimentResult>();
    PUBLIC_LANDING_SENTIMENT_TICKERS.forEach(({ symbol }, index) => {
      const data = queries[index]?.data;
      if (data) map.set(symbol, data);
    });
    return map;
  }, [queries]);

  const selectedData = bySymbol.get(selectedSymbol);

  return (
    <div className="space-y-4">
      {isLoading && !hasAnyData && (
        <div className="grid grid-cols-2 gap-3 md:grid-cols-3 lg:grid-cols-6">
          {PUBLIC_LANDING_SENTIMENT_TICKERS.map(({ symbol }) => (
            <div
              key={symbol}
              className="h-36 animate-pulse rounded-2xl bg-[var(--mg-border-ghost)]/50"
            />
          ))}
        </div>
      )}

      {allFailed && (
        <div className="mg-card rounded-2xl border border-rose-500/20 bg-rose-500/5 p-5 text-center">
          <p className="text-sm font-medium text-rose-700">
            Không tải được dữ liệu tâm lý thị trường
          </p>
          <p className="mt-2 text-xs text-[var(--mg-text-secondary)]">
            Kiểm tra gateway và SentimentAnalysisService đang chạy, rồi làm mới trang.
          </p>
        </div>
      )}

      {hasAnyData && (
        <>
          <p className="text-[11px] text-[var(--mg-text-muted)]">
            Phân tích tâm lý từ tin tài chính (24h gần nhất) — dữ liệu trực tiếp từ
            SentimentAnalysisService
          </p>

          <div className="grid grid-cols-2 gap-3 md:grid-cols-3 lg:grid-cols-6">
            {PUBLIC_LANDING_SENTIMENT_TICKERS.map(({ symbol, label }, index) => {
              const query = queries[index];
              const data = query?.data;

              if (query?.isLoading && !data) {
                return (
                  <div
                    key={symbol}
                    className="h-36 animate-pulse rounded-2xl bg-[var(--mg-border-ghost)]/50"
                  />
                );
              }

              if (query?.isError || !data) {
                return (
                  <div
                    key={symbol}
                    className="mg-card flex h-36 flex-col items-center justify-center rounded-2xl border border-dashed border-rose-500/25 p-3 text-center"
                  >
                    <p className="font-mono text-[10px] font-bold text-[var(--mg-text-muted)]">
                      {symbol}
                    </p>
                    <p className="mt-1 text-[10px] text-rose-600">Lỗi tải dữ liệu</p>
                  </div>
                );
              }

              return (
                <PublicSentimentTile
                  key={symbol}
                  symbol={symbol}
                  label={label}
                  data={data}
                  selected={selectedSymbol === symbol}
                  onSelect={() => setSelectedSymbol(symbol)}
                />
              );
            })}
          </div>

          {selectedData && (
            <div className="mg-card rounded-2xl border-[var(--mg-border-ghost)] p-5">
              <div className="mb-4 flex items-center gap-2">
                <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-emerald-500/10">
                  <TrendingUp className="h-4 w-4 text-emerald-600" />
                </div>
                <div>
                  <p className="text-xs font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
                    Chi tiết —{" "}
                    {
                      PUBLIC_LANDING_SENTIMENT_TICKERS.find(
                        (t) => t.symbol === selectedSymbol,
                      )?.label
                    }
                  </p>
                  <p className="font-mono text-sm font-black text-[var(--mg-text-primary)]">
                    {selectedSymbol}
                  </p>
                </div>
              </div>
              <PublicTickerSentimentCardVi data={selectedData} />
            </div>
          )}
        </>
      )}
    </div>
  );
}

/** Vietnamese labels for the detailed sentiment card */
function PublicTickerSentimentCardVi({
  data,
}: {
  data: TickerSentimentResult;
}) {
  const SENTIMENT_VI: Record<string, string> = {
    bullish: "Tích cực",
    bearish: "Tiêu cực",
    neutral: "Trung lập",
  };
  const sentimentStyles: Record<string, { badge: string; text: string }> = {
    bullish: {
      badge: "mg-badge-success",
      text: "text-[var(--mg-success)]",
    },
    bearish: {
      badge: "bg-red-500/10 text-red-600 border border-red-500/20",
      text: "text-red-600",
    },
    neutral: {
      badge: "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]",
      text: "text-[var(--mg-text-secondary)]",
    },
  };
  const style = sentimentStyles[data.sentiment] ?? sentimentStyles.neutral;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="mb-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            Mã / chỉ số
          </p>
          <p className="text-2xl font-black leading-none tracking-tighter text-[var(--mg-text-primary)]">
            {data.ticker}
          </p>
        </div>
        <div className={`mg-badge ${style.badge} scale-110`}>
          <span className="mr-1.5 opacity-70">Tâm lý</span>
          <span className="font-black">{SENTIMENT_VI[data.sentiment] ?? data.sentiment}</span>
        </div>
      </div>

      <div className="grid grid-cols-3 gap-3 rounded-2xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-3">
        <div className="space-y-1">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Tích cực
          </p>
          <p className={`text-lg font-bold leading-none mg-data ${sentimentStyles.bullish.text}`}>
            {(data.bullish_score * 100).toFixed(1)}%
          </p>
        </div>
        <div className="space-y-1">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Tiêu cực
          </p>
          <p className={`text-lg font-bold leading-none mg-data ${sentimentStyles.bearish.text}`}>
            {(data.bearish_score * 100).toFixed(1)}%
          </p>
        </div>
        <div className="space-y-1">
          <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Trung lập
          </p>
          <p className={`text-lg font-bold leading-none mg-data ${sentimentStyles.neutral.text}`}>
            {(data.neutral_score * 100).toFixed(1)}%
          </p>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
        <div className="flex items-center gap-1.5">
          <span className="text-[11px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Bài viết:
          </span>
          <span className="text-[11px] font-bold text-[var(--mg-text-primary)] mg-data opacity-90">
            {data.article_count}
          </span>
        </div>
        <div className="flex items-center gap-1.5">
          <span className="text-[11px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Mô hình:
          </span>
          <span className="text-[11px] font-bold text-[var(--mg-accent-start)] opacity-90">
            {data.provider_used}
          </span>
        </div>
      </div>
    </div>
  );
}
