import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { apiRequest } from "@/lib/api/http";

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
      return apiRequest<StockNewsItem[]>(
        `/api/sentiment/v1/news/${symbol}`,
        {
          accessToken,
        },
      );
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 5 * 60 * 1000,
  });
}
