import { apiRequest } from "@/lib/api/http";

export interface ArticleResponse {
  id: string;
  source: string;
  ticker?: string;
  title: string;
  content: string;
  url: string;
  published_at: string;
  created_at: string;
}

export interface ArticleListResponse {
  total: number;
  limit: number;
  offset: number;
  items: ArticleResponse[];
}

export interface GetArticlesParams {
  ticker?: string;
  source?: string;
  from_date?: string;
  to_date?: string;
  keyword?: string;
  limit?: number;
  offset?: number;
}

export async function getArticles(params?: GetArticlesParams, accessToken?: string): Promise<ArticleListResponse> {
  const searchParams = new URLSearchParams();
  if (params) {
    if (params.ticker) searchParams.append("ticker", params.ticker);
    if (params.source) searchParams.append("source", params.source);
    if (params.from_date) searchParams.append("from_date", params.from_date);
    if (params.to_date) searchParams.append("to_date", params.to_date);
    if (params.keyword) searchParams.append("keyword", params.keyword);
    if (params.limit !== undefined) searchParams.append("limit", params.limit.toString());
    if (params.offset !== undefined) searchParams.append("offset", params.offset.toString());
  }

  const queryStr = searchParams.toString();
  const path = `/api/news/v1/articles${queryStr ? `?${queryStr}` : ""}`;
  return apiRequest<ArticleListResponse>(path, { accessToken });
}

export async function getArticleById(id: string, accessToken?: string): Promise<ArticleResponse> {
  return apiRequest<ArticleResponse>(`/api/news/v1/articles/${id}`, { accessToken });
}
