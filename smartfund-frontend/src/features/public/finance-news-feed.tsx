"use client";

import { useQuery } from "@tanstack/react-query";
import { Newspaper, ExternalLink, Clock } from "lucide-react";
import { fetchPublicTickerNewsClient } from "@/lib/api/public-sentiment";
import type { SentimentNewsItem } from "@/lib/api/sentiment";

const NEWS_TICKER = "VNINDEX";

const SENTIMENT_VI: Record<string, string> = {
  bullish: "Tích cực",
  bearish: "Tiêu cực",
  neutral: "Trung lập",
};

function timeAgo(dateString: string | null | undefined): string {
  if (!dateString) return "";
  const date = new Date(dateString);
  const now = new Date();
  const diff = Math.floor((now.getTime() - date.getTime()) / 1000);
  if (diff < 60) return "vừa xong";
  if (diff < 3600) return `${Math.floor(diff / 60)} phút trước`;
  if (diff < 86400) return `${Math.floor(diff / 3600)} giờ trước`;
  return `${Math.floor(diff / 86400)} ngày trước`;
}

type FinanceNewsFeedProps = {
  initialNews?: SentimentNewsItem[];
};

export function FinanceNewsFeed({ initialNews = [] }: FinanceNewsFeedProps) {
  const newsQuery = useQuery({
    queryKey: ["public", "news", NEWS_TICKER],
    queryFn: () => fetchPublicTickerNewsClient(NEWS_TICKER, 12),
    initialData: initialNews.length > 0 ? initialNews : undefined,
    staleTime: 120_000,
  });

  const articles = newsQuery.data ?? [];

  return (
    <div className="mg-card rounded-2xl border-[var(--mg-border-ghost)] p-5">
      <div className="mb-4 flex items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <Newspaper size={16} className="text-[var(--mg-accent-start)]" />
          <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
            Tin tài chính
          </p>
        </div>
        <span className="font-mono text-[10px] text-[var(--mg-text-muted)]">{NEWS_TICKER}</span>
      </div>

      {newsQuery.isLoading && articles.length === 0 && (
        <div className="space-y-3">
          {[1, 2, 3].map((i) => (
            <div key={i} className="h-16 animate-pulse rounded-xl bg-[var(--mg-border-ghost)]/50" />
          ))}
        </div>
      )}

      {newsQuery.isError && (
        <p className="py-6 text-center text-xs text-rose-600">
          Không tải được tin từ SentimentAnalysisService.
        </p>
      )}

      {!newsQuery.isLoading && !newsQuery.isError && articles.length === 0 && (
        <p className="py-6 text-center text-xs text-[var(--mg-text-muted)]">
          Chưa có bài viết trong cửa sổ thời gian hiện tại.
        </p>
      )}

      <div className="space-y-3">
        {articles.map((article) => (
          <a
            key={article.url}
            href={article.url}
            target="_blank"
            rel="noreferrer"
            className="group flex items-start gap-3 rounded-xl p-3 transition-colors hover:bg-[var(--mg-surface)]"
          >
            <div className="min-w-0 flex-1">
              <div className="mb-0.5 flex flex-wrap items-center gap-2">
                <span className="text-[10px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
                  {article.source}
                </span>
                <span
                  className={`rounded px-1.5 py-0.5 text-[10px] font-bold uppercase ${
                    article.sentiment === "bullish"
                      ? "bg-emerald-500/15 text-emerald-700"
                      : article.sentiment === "bearish"
                        ? "bg-rose-500/15 text-rose-700"
                        : "bg-[var(--mg-border-ghost)] text-[var(--mg-text-secondary)]"
                  }`}
                >
                  {SENTIMENT_VI[article.sentiment] ?? article.sentiment}
                </span>
              </div>
              <h4 className="text-[13px] font-semibold leading-snug text-[var(--mg-text-primary)] transition-colors group-hover:text-[var(--mg-accent-start)]">
                {article.title}
              </h4>
              {article.summary && (
                <p className="mt-1 line-clamp-2 text-[11px] leading-relaxed text-[var(--mg-text-secondary)]">
                  {article.summary}
                </p>
              )}
              {article.published_at && (
                <span className="mt-1.5 inline-flex items-center gap-1 text-[10px] text-[var(--mg-text-muted)]">
                  <Clock size={10} />
                  {timeAgo(article.published_at)}
                </span>
              )}
            </div>
            <ExternalLink
              size={12}
              className="mt-1 shrink-0 text-[var(--mg-text-muted)] opacity-0 transition-opacity group-hover:opacity-100"
            />
          </a>
        ))}
      </div>
    </div>
  );
}
