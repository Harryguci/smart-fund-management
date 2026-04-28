import * as React from "react";
import { useTranslations } from "next-intl";

interface NewsItem {
  id: string;
  headline: string;
  source: string;
  timeAgo: string;
  sentiment: "positive" | "negative" | "neutral";
}

// Mocked news since we don't have a backend endpoint for this yet
const mockNews: Record<string, NewsItem[]> = {
  AAPL: [
    { id: "1", headline: "Apple releases new AI-powered features for upcoming devices", source: "TechDaily", timeAgo: "2h ago", sentiment: "positive" },
    { id: "2", headline: "Q3 Earnings beat expectations amid strong services growth", source: "FinanceWire", timeAgo: "5h ago", sentiment: "positive" },
    { id: "3", headline: "Supply chain disruptions may delay next-gen displays", source: "Global Markets", timeAgo: "1d ago", sentiment: "negative" },
  ],
  MSFT: [
    { id: "4", headline: "Microsoft expands Azure cloud capabilities globally", source: "Cloud News", timeAgo: "1h ago", sentiment: "positive" },
    { id: "5", headline: "Activision acquisition yields early positive returns", source: "Gaming Insider", timeAgo: "3h ago", sentiment: "positive" },
  ],
};

interface CompanyNewsProps {
  symbol: string;
}

export function CompanyNews({ symbol }: CompanyNewsProps) {
  const t = useTranslations("AdminMarket");
  
  // fallback to generic news
  const newsList = mockNews[symbol] || [
    { id: "6", headline: `${symbol} sees increased trading volume today`, source: "MarketWatch", timeAgo: "1h ago", sentiment: "neutral" },
    { id: "7", headline: `Analysts upgrade ${symbol} outlook for Q4`, source: "StreetTalk", timeAgo: "4h ago", sentiment: "positive" },
  ];

  return (
    <div className="w-full mg-card p-4 flex flex-col gap-4">
      <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
        {t("companyNewsTitle", { defaultValue: "Latest News" })}
      </h3>
      <div className="flex flex-col gap-3">
        {newsList.map((news) => (
          <div key={news.id} className="group cursor-pointer rounded-md p-3 bg-[var(--mg-bg-subtle)] hover:bg-[var(--mg-bg-elevated)] transition-colors border border-transparent hover:border-[var(--mg-border-strong)]">
            <div className="flex items-start justify-between gap-4">
              <h4 className="text-sm text-[var(--mg-text-primary)] group-hover:text-[var(--mg-accent-start)] transition-colors line-clamp-2">
                {news.headline}
              </h4>
              <div className="shrink-0 flex items-center">
                {news.sentiment === "positive" && <span className="w-2 h-2 rounded-full bg-emerald-500" />}
                {news.sentiment === "negative" && <span className="w-2 h-2 rounded-full bg-rose-500" />}
                {news.sentiment === "neutral" && <span className="w-2 h-2 rounded-full bg-gray-400" />}
              </div>
            </div>
            <div className="flex items-center gap-2 mt-2 text-xs text-[var(--mg-text-muted)]">
              <span className="font-semibold text-[var(--mg-text-secondary)]">{news.source}</span>
              <span>•</span>
              <span>{news.timeAgo}</span>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
