"use client";

import React, { useState, useEffect, useCallback } from "react";
import { Search, Calendar, ExternalLink, RefreshCw, FilterX } from "lucide-react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { getArticles, type ArticleResponse, type GetArticlesParams } from "@/lib/api/news";
import { SymbolAutocompleteInput } from "@/features/market-data/components/symbol-autocomplete-input";

interface NewsBrowserProps {
  initialTicker?: string;
  initialSource?: string;
  hideFilters?: boolean;
}

const inputClassName =
  "w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] transition-all focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] disabled:cursor-not-allowed disabled:opacity-60";

export function NewsBrowser({ initialTicker, initialSource, hideFilters = false }: NewsBrowserProps) {
  const t = useTranslations("News");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const [articles, setArticles] = useState<ArticleResponse[]>([]);
  const [total, setTotal] = useState(0);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [keyword, setKeyword] = useState("");
  const [ticker, setTicker] = useState(initialTicker || "");
  const [source, setSource] = useState(initialSource || "");
  const [page, setPage] = useState(1);
  const limit = 20;

  const fetchNews = useCallback(async () => {
    if (!accessToken) return;
    setIsLoading(true);
    setError(null);
    try {
      const params: GetArticlesParams = {
        limit,
        offset: (page - 1) * limit,
      };
      if (keyword.trim()) params.keyword = keyword.trim();
      if (ticker.trim()) params.ticker = ticker.trim();
      if (source.trim()) params.source = source.trim();

      const response = await getArticles(params, accessToken);
      setArticles(response.items);
      setTotal(response.total);
    } catch (err: any) {
      setError(err.message || t("fetchError"));
    } finally {
      setIsLoading(false);
    }
  }, [keyword, ticker, source, page, limit, t, accessToken]);

  useEffect(() => {
    if (accessToken) {
      fetchNews();
    }
  }, [fetchNews, accessToken]);

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    fetchNews();
  };

  const handleReset = () => {
    setKeyword("");
    setTicker(initialTicker || "");
    setSource(initialSource || "");
    setPage(1);
  };

  const totalPages = Math.ceil(total / limit);

  return (
    <div className="flex flex-col space-y-6">
      {!hideFilters && (
        <form
          onSubmit={handleSearch}
          className="flex flex-wrap gap-4 rounded-2xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4"
        >
          <div className="min-w-[200px] flex-1">
            <label className="mb-1 block pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("searchKeyword")}
            </label>
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-[var(--mg-text-muted)]" size={16} />
              <input
                type="text"
                value={keyword}
                onChange={(e) => setKeyword(e.target.value)}
                placeholder={t("searchPlaceholder")}
                className={`${inputClassName} py-2 pl-9 pr-4`}
              />
            </div>
          </div>
          <div className="w-full sm:w-48">
            <label className="mb-1 block pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("filterTicker")}
            </label>
            <SymbolAutocompleteInput
              value={ticker}
              onChange={setTicker}
              placeholder="e.g. HPG"
              disabled={!!initialTicker}
              className={inputClassName}
              noResultsLabel={t("noSymbolMatches")}
            />
          </div>
          <div className="w-full sm:w-48">
            <label className="mb-1 block pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("filterSource")}
            </label>
            <input
              type="text"
              value={source}
              onChange={(e) => setSource(e.target.value)}
              placeholder="e.g. cafef"
              disabled={!!initialSource}
              className={inputClassName}
            />
          </div>
          <div className="flex items-end gap-2">
            <button type="submit" className="mg-btn-primary flex h-10 items-center gap-2 px-4 text-sm">
              {isLoading ? <RefreshCw className="animate-spin" size={16} /> : <Search size={16} />}
              {t("searchBtn")}
            </button>
            <button type="button" onClick={handleReset} className="mg-btn-secondary flex h-10 items-center gap-2 px-4 text-sm">
              <FilterX size={16} />
            </button>
          </div>
        </form>
      )}

      {error && (
        <div className="rounded-xl border border-[var(--mg-danger)]/40 bg-[var(--mg-danger)]/10 p-4 text-sm text-[var(--mg-danger)]">
          {error}
        </div>
      )}

      <div className="relative min-h-[400px]">
        {isLoading && (
          <div className="absolute inset-0 z-10 flex items-center justify-center bg-[var(--mg-overlay)] backdrop-blur-sm">
            <div className="flex flex-col items-center gap-2">
              <RefreshCw className="animate-spin text-[var(--mg-accent-start)]" size={32} />
              <span className="text-sm font-medium text-[var(--mg-text-secondary)]">{t("loading")}</span>
            </div>
          </div>
        )}

        {!isLoading && articles.length === 0 && !error ? (
          <div className="flex h-64 flex-col items-center justify-center rounded-2xl border border-dashed border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]">
            <span className="text-[var(--mg-text-muted)]">{t("noResults")}</span>
          </div>
        ) : (
          <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
            {articles.map((article) => (
              <a
                key={article.id}
                href={article.url}
                target="_blank"
                rel="noopener noreferrer"
                className="mg-card group flex flex-col justify-between !p-5 transition-all hover:border-[var(--mg-accent-start)]/40"
              >
                <div>
                  <div className="mb-3 flex items-center justify-between text-xs text-[var(--mg-text-muted)]">
                    <span className="rounded-full bg-[var(--mg-accent-start)]/15 px-2.5 py-1 font-medium text-[var(--mg-accent-start)]">
                      {article.source}
                    </span>
                    {article.ticker && (
                      <span className="font-semibold text-[var(--mg-text-secondary)]">{article.ticker}</span>
                    )}
                  </div>
                  <h3 className="mb-2 line-clamp-2 text-base font-semibold leading-snug text-[var(--mg-text-primary)] transition-colors group-hover:text-[var(--mg-accent-start)]">
                    {article.title}
                  </h3>
                  <p className="mb-4 line-clamp-3 text-sm text-[var(--mg-text-secondary)]">{article.content}</p>
                </div>
                <div className="flex items-center justify-between border-t border-[var(--mg-border-ghost)] pt-3 text-xs text-[var(--mg-text-muted)]">
                  <div className="flex items-center gap-1.5">
                    <Calendar size={14} />
                    {new Date(article.published_at).toLocaleDateString()}
                  </div>
                  <div className="flex items-center gap-1 font-medium text-[var(--mg-accent-start)] opacity-0 transition-opacity group-hover:opacity-100">
                    {t("readMore")} <ExternalLink size={14} />
                  </div>
                </div>
              </a>
            ))}
          </div>
        )}
      </div>

      {totalPages > 1 && (
        <div className="flex items-center justify-between border-t border-[var(--mg-border-ghost)] pt-4 text-sm">
          <span className="text-[var(--mg-text-secondary)]">
            {t("showing")} <span className="font-medium text-[var(--mg-text-primary)]">{(page - 1) * limit + 1}</span> -{" "}
            <span className="font-medium text-[var(--mg-text-primary)]">{Math.min(page * limit, total)}</span> {t("of")}{" "}
            <span className="font-medium text-[var(--mg-text-primary)]">{total}</span> {t("results")}
          </span>
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={() => setPage((p) => Math.max(1, p - 1))}
              disabled={page === 1}
              className="mg-btn-secondary px-3 py-1.5 text-xs disabled:opacity-50"
            >
              {t("prev")}
            </button>
            <span className="px-2 font-medium text-[var(--mg-text-primary)]">{page}</span>
            <button
              type="button"
              onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
              disabled={page === totalPages}
              className="mg-btn-secondary px-3 py-1.5 text-xs disabled:opacity-50"
            >
              {t("next")}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
