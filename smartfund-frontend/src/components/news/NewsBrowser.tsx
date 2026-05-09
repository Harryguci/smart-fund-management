"use client";

import React, { useState, useEffect, useCallback } from "react";
import { Search, Calendar, ExternalLink, RefreshCw, FilterX } from "lucide-react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { getArticles, type ArticleResponse, type GetArticlesParams } from "@/lib/api/news";

interface NewsBrowserProps {
  initialTicker?: string;
  initialSource?: string;
  hideFilters?: boolean;
}

export function NewsBrowser({ initialTicker, initialSource, hideFilters = false }: NewsBrowserProps) {
  const t = useTranslations("News");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const [articles, setArticles] = useState<ArticleResponse[]>([]);
  const [total, setTotal] = useState(0);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Filters state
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
    setPage(1); // Reset to first page on search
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
      {/* Filters */}
      {!hideFilters && (
        <form onSubmit={handleSearch} className="flex flex-wrap gap-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
          <div className="flex-1 min-w-[200px]">
            <label className="mb-1 block text-xs font-semibold uppercase tracking-wider text-slate-500">
              {t("searchKeyword")}
            </label>
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" size={16} />
              <input
                type="text"
                value={keyword}
                onChange={(e) => setKeyword(e.target.value)}
                placeholder={t("searchPlaceholder")}
                className="w-full rounded-lg border border-slate-300 py-2 pl-9 pr-4 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
              />
            </div>
          </div>
          <div className="w-full sm:w-48">
            <label className="mb-1 block text-xs font-semibold uppercase tracking-wider text-slate-500">
              {t("filterTicker")}
            </label>
            <input
              type="text"
              value={ticker}
              onChange={(e) => setTicker(e.target.value.toUpperCase())}
              placeholder="e.g. HPG"
              disabled={!!initialTicker}
              className="w-full rounded-lg border border-slate-300 px-4 py-2 text-sm disabled:bg-slate-100 disabled:text-slate-500 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
          <div className="w-full sm:w-48">
            <label className="mb-1 block text-xs font-semibold uppercase tracking-wider text-slate-500">
              {t("filterSource")}
            </label>
            <input
              type="text"
              value={source}
              onChange={(e) => setSource(e.target.value)}
              placeholder="e.g. cafef"
              disabled={!!initialSource}
              className="w-full rounded-lg border border-slate-300 px-4 py-2 text-sm disabled:bg-slate-100 disabled:text-slate-500 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
          <div className="flex items-end gap-2">
            <button
              type="submit"
              className="flex h-[38px] items-center gap-2 rounded-lg bg-blue-600 px-4 text-sm font-medium text-white hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:ring-offset-1"
            >
              {isLoading ? <RefreshCw className="animate-spin" size={16} /> : <Search size={16} />}
              {t("searchBtn")}
            </button>
            <button
              type="button"
              onClick={handleReset}
              className="flex h-[38px] items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-medium text-slate-700 hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-slate-500 focus:ring-offset-1"
            >
              <FilterX size={16} />
            </button>
          </div>
        </form>
      )}

      {/* Error State */}
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
          {error}
        </div>
      )}

      {/* Results List */}
      <div className="relative min-h-[400px]">
        {isLoading && (
          <div className="absolute inset-0 z-10 flex items-center justify-center bg-white/50 backdrop-blur-sm">
            <div className="flex flex-col items-center gap-2">
              <RefreshCw className="animate-spin text-blue-600" size={32} />
              <span className="text-sm font-medium text-slate-600">{t("loading")}</span>
            </div>
          </div>
        )}

        {!isLoading && articles.length === 0 && !error ? (
          <div className="flex h-64 flex-col items-center justify-center rounded-xl border border-dashed border-slate-300 bg-slate-50">
            <span className="text-slate-500">{t("noResults")}</span>
          </div>
        ) : (
          <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
            {articles.map((article) => (
              <a
                key={article.id}
                href={article.url}
                target="_blank"
                rel="noopener noreferrer"
                className="group flex flex-col justify-between rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition-all hover:border-blue-300 hover:shadow-md"
              >
                <div>
                  <div className="mb-3 flex items-center justify-between text-xs text-slate-500">
                    <span className="rounded-full bg-blue-50 px-2.5 py-1 font-medium text-blue-700">
                      {article.source}
                    </span>
                    {article.ticker && (
                      <span className="font-semibold text-slate-700">{article.ticker}</span>
                    )}
                  </div>
                  <h3 className="mb-2 line-clamp-2 text-base font-semibold leading-snug text-slate-900 group-hover:text-blue-600">
                    {article.title}
                  </h3>
                  <p className="mb-4 line-clamp-3 text-sm text-slate-600">
                    {article.content}
                  </p>
                </div>
                <div className="flex items-center justify-between border-t border-slate-100 pt-3 text-xs text-slate-500">
                  <div className="flex items-center gap-1.5">
                    <Calendar size={14} />
                    {new Date(article.published_at).toLocaleDateString()}
                  </div>
                  <div className="flex items-center gap-1 font-medium text-blue-600 opacity-0 transition-opacity group-hover:opacity-100">
                    {t("readMore")} <ExternalLink size={14} />
                  </div>
                </div>
              </a>
            ))}
          </div>
        )}
      </div>

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-between border-t border-slate-200 pt-4 text-sm">
          <span className="text-slate-600">
            {t("showing")} <span className="font-medium">{(page - 1) * limit + 1}</span> -{" "}
            <span className="font-medium">{Math.min(page * limit, total)}</span> {t("of")}{" "}
            <span className="font-medium">{total}</span> {t("results")}
          </span>
          <div className="flex items-center gap-2">
            <button
              onClick={() => setPage((p) => Math.max(1, p - 1))}
              disabled={page === 1}
              className="rounded-md border border-slate-300 px-3 py-1.5 font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
              {t("prev")}
            </button>
            <span className="px-2 font-medium text-slate-900">{page}</span>
            <button
              onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
              disabled={page === totalPages}
              className="rounded-md border border-slate-300 px-3 py-1.5 font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
              {t("next")}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
