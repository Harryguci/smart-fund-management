export type FundRagDocument = {
  documentId: string;
  title: string;
  uploadedAt: string;
  docType: string;
  status: "processing" | "ready" | "failed";
  errorMessage?: string | null;
};

export type FundRagSource = {
  documentId: string;
  title: string;
  page: number;
  snippet: string;
  score?: number;
  chunkId?: string;
  sourceType?: "document" | "web" | "news";
  url?: string | null;
  displayUrl?: string | null;
  publishedAt?: string | null;
};

export type FundRagQueryContext = {
  portfolioId?: string;
  symbols?: string[];
  asOf?: string;
  view?: "holdings" | "risk" | "flows" | "public";
  useWebSearch?: boolean;
  webSearchQuery?: string;
  webSearchFreshness?: string;
  webSearchMaxResults?: number;
  fundName?: string;
  includePortfolioContext?: boolean;
};

export type ChatMessageRole = "user" | "assistant";

export type ChatMessage = {
  id: string;
  role: ChatMessageRole;
  content: string;
  timestamp: string;
  sources?: FundRagSource[];
  confidence?: number;
  latencyMs?: number;
  disclaimer?: string;
  conversationId?: string;
};

export type ChatConversation = {
  id: string;
  title: string;
  messages: ChatMessage[];
  createdAt: string;
  updatedAt: string;
};

export type FundRagAnswer = {
  answer: string;
  confidence: number;
  conversationId?: string;
  latencyMs?: number;
  disclaimer?: string;
  sources: FundRagSource[];
};
