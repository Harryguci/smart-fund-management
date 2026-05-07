"use client";

import { useState } from "react";
import {
  FINANCE_NEWS,
  type NewsArticle,
} from "@/features/public/public-mock-data";
import { Newspaper, ExternalLink, Clock, Building2 } from "lucide-react";

function timeAgo(dateString: string): string {
  const date = new Date(dateString);
  const now = new Date();
  const diff = Math.floor((now.getTime() - date.getTime()) / 1000);
  if (diff < 60) return "just now";
  if (diff < 3600) return `${Math.floor(diff / 60)}m ago`;
  if (diff < 86400) return `${Math.floor(diff / 3600)}h ago`;
  return `${Math.floor(diff / 86400)}d ago`;
}

const CATEGORIES = [
  { key: "all", label: "All" },
  { key: "market", label: "Market" },
  { key: "economy", label: "Economy" },
  { key: "fund", label: "Funds" },
  { key: "regulation", label: "Regulation" },
] as const;

const CATEGORY_EMOJIS: Record<string, string> = {
  market: "📊",
  economy: "🏛️",
  fund: "💰",
  regulation: "📋",
};

export function FinanceNewsFeed() {
  const [activeCategory, setActiveCategory] = useState("all");

  const filtered =
    activeCategory === "all"
      ? FINANCE_NEWS
      : FINANCE_NEWS.filter((n) => n.category === activeCategory);

  return (
    <div className="mg-card p-5 rounded-2xl border-[var(--mg-border-ghost)]">
      {/* Header */}
      <div className="flex items-center justify-between gap-3 mb-4">
        <div className="flex items-center gap-2">
          <Newspaper size={16} className="text-[var(--mg-accent-start)]" />
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.15em]">
            Financial news
          </p>
        </div>
      </div>

      {/* Category filters */}
      <div className="flex flex-wrap gap-1.5 mb-4">
        {CATEGORIES.map((cat) => (
          <button
            key={cat.key}
            onClick={() => setActiveCategory(cat.key)}
            className={`text-[11px] font-semibold px-2.5 py-1 rounded-full transition-colors ${
              activeCategory === cat.key
                ? "bg-[var(--mg-accent-start)]/15 text-[var(--mg-accent-start)]"
                : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] bg-[var(--mg-border-ghost)]/40"
            }`}
          >
            {cat.label}
          </button>
        ))}
      </div>

      {/* News items */}
      <div className="space-y-3">
        {filtered.length === 0 && (
          <p className="text-xs text-[var(--mg-text-muted)] text-center py-6">
            No articles in this category.
          </p>
        )}
        {filtered.map((article) => (
          <div
            key={article.id}
            className="group flex items-start gap-3 p-3 rounded-xl hover:bg-[var(--mg-surface)] transition-colors cursor-pointer"
          >
            {/* Category icon */}
            <div className="shrink-0 w-8 h-8 rounded-lg bg-[var(--mg-border-ghost)]/60 flex items-center justify-center text-sm">
              {CATEGORY_EMOJIS[article.category] ?? "📰"}
            </div>

            {/* Content */}
            <div className="min-w-0 flex-1">
              <div className="flex items-center gap-2 mb-0.5">
                <span className="text-[10px] font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider">
                  {article.source}
                </span>
                {article.ticker && (
                  <span className="text-[10px] font-mono font-bold text-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/10 px-1.5 py-0.5 rounded">
                    {article.ticker}
                  </span>
                )}
              </div>
              <h4 className="text-[13px] font-semibold text-[var(--mg-text-primary)] leading-snug group-hover:text-[var(--mg-accent-start)] transition-colors">
                {article.title}
              </h4>
              <p className="text-[11px] text-[var(--mg-text-secondary)] mt-1 line-clamp-2 leading-relaxed">
                {article.summary}
              </p>
              <div className="flex items-center gap-3 mt-1.5">
                <span className="inline-flex items-center gap-1 text-[10px] text-[var(--mg-text-muted)]">
                  <Clock size={10} />
                  {timeAgo(article.publishedAt)}
                </span>
                {article.author && (
                  <span className="inline-flex items-center gap-1 text-[10px] text-[var(--mg-text-muted)]">
                    <Building2 size={10} />
                    {article.author}
                  </span>
                )}
              </div>
            </div>

            {/* Open link */}
            <ExternalLink
              size={12}
              className="shrink-0 text-[var(--mg-text-muted)] opacity-0 group-hover:opacity-100 transition-opacity mt-1"
            />
          </div>
        ))}
      </div>
    </div>
  );
}
