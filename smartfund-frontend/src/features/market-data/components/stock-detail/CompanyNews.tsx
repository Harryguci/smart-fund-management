import * as React from "react";
import { useTranslations } from "next-intl";
import { useStockNews } from "../../queries/use-stock-news";
import dayjs from "dayjs";
import relativeTime from "dayjs/plugin/relativeTime";
import "dayjs/locale/vi";

dayjs.extend(relativeTime);
dayjs.locale("vi");


interface CompanyNewsProps {
  symbol: string;
}

export function CompanyNews({ symbol }: CompanyNewsProps) {
  const t = useTranslations("AdminMarket");
  const { data: newsList, isLoading, error } = useStockNews(symbol);

  if (isLoading) {
    return (
      <div className="w-full mg-card p-4 flex flex-col gap-4 animate-pulse">
        <div className="h-4 w-24 bg-[var(--mg-bg-subtle)] rounded" />
        {[1, 2, 3].map((i) => (
          <div key={i} className="h-20 bg-[var(--mg-bg-subtle)] rounded" />
        ))}
      </div>
    );
  }

  if (error) {
    return (
      <div className="w-full mg-card p-4 text-center text-sm text-rose-500">
        {t("errorLoadingNews", { defaultValue: "Error loading news" })}
      </div>
    );
  }

  const hasNews = newsList && newsList.length > 0;

  return (
    <div className="w-full mg-card p-4 flex flex-col gap-4">
      <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
        {t("companyNewsTitle", { defaultValue: "Latest News" })}
      </h3>
      <div className="flex flex-col gap-3">
        {!hasNews ? (
          <div className="text-sm text-[var(--mg-text-muted)] italic py-4">
            {t("noNewsFound", { defaultValue: "No recent news found for this company." })}
          </div>
        ) : (
          newsList.map((news, idx) => {
            const timeAgo = news.published_at 
              ? dayjs(news.published_at).fromNow()
              : "";

              
            return (
              <a 
                key={idx} 
                href={news.url} 
                target="_blank" 
                rel="noopener noreferrer"
                className="group cursor-pointer rounded-md p-3 bg-[var(--mg-bg-subtle)] hover:bg-[var(--mg-bg-elevated)] transition-colors border border-transparent hover:border-[var(--mg-border-strong)]"
              >
                <div className="flex items-start justify-between gap-4">
                  <h4 className="text-sm text-[var(--mg-text-primary)] group-hover:text-[var(--mg-accent-start)] transition-colors line-clamp-2">
                    {news.title}
                  </h4>
                  <div className="shrink-0 flex items-center pt-1">
                    {news.sentiment === "positive" && <span className="w-2 h-2 rounded-full bg-emerald-500 shadow-[0_0_8px_rgba(16,185,129,0.5)]" />}
                    {news.sentiment === "negative" && <span className="w-2 h-2 rounded-full bg-rose-500 shadow-[0_0_8px_rgba(244,63,94,0.5)]" />}
                    {news.sentiment === "neutral" && <span className="w-2 h-2 rounded-full bg-gray-400" />}
                  </div>
                </div>
                <div className="flex items-center gap-2 mt-2 text-xs text-[var(--mg-text-muted)]">
                  <span className="font-semibold text-[var(--mg-text-secondary)]">{news.source}</span>
                  {timeAgo && (
                    <>
                      <span>•</span>
                      <span>{timeAgo}</span>
                    </>
                  )}
                </div>
              </a>
            );
          })
        )}
      </div>
    </div>
  );
}
