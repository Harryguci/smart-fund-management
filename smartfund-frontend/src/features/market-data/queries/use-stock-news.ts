import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { apiRequest } from "@/lib/api/http";
import { getArticles, type ArticleResponse } from "@/lib/api/news";

export interface StockNewsItem {
  title: string;
  url: string;
  summary: string | null;
  source: string;
  published_at: string | null;
  tickers: string[];
  sentiment: "positive" | "negative" | "neutral";
  confidence: number;
}

export function useStockNews(symbol: string) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["stock-news", symbol],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");

      // Fetch from NewsCrawlerService via gateway with ticker filter
      const response = await getArticles(
        { ticker: symbol, limit: 20 },
        accessToken,
      );

      // Map ArticleResponse to StockNewsItem (sentiment defaults to neutral)
      return (response.items ?? []).map((article: ArticleResponse) => ({
        title: article.title,
        url: article.url,
        summary: article.content ?? article.title,
        source: article.source,
        published_at: article.published_at,
        tickers: article.ticker ? [article.ticker] : [],
        sentiment: "neutral" as string,
        confidence: 0,
      }));
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 5 * 60 * 1000,
  });
}
