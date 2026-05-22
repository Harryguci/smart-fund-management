"use client";

import * as React from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { Sparkles } from "lucide-react";
import { getSentimentExplain } from "@/lib/api/sentiment";
import type { TickerSentimentResult } from "@/lib/api/sentiment";

type SentimentAiExplainProps = {
  ticker: string;
  accessToken: string | undefined;
  sentiment: TickerSentimentResult | undefined;
  lookbackHours?: number;
  limit?: number;
};

export function SentimentAiExplain({
  ticker,
  accessToken,
  sentiment,
  lookbackHours = 24,
  limit = 50,
}: SentimentAiExplainProps) {
  const t = useTranslations("AdminAiSentiment");
  /** Admin sentiment explain is always Vietnamese (VN market). */
  const explainLanguage = "vi";

  const explainQuery = useQuery({
    queryKey: [
      "sentiment",
      "explain",
      ticker,
      lookbackHours,
      limit,
      explainLanguage,
      sentiment?.to_timestamp,
    ],
    enabled: Boolean(accessToken && ticker && sentiment),
    queryFn: () =>
      getSentimentExplain(ticker, accessToken!, {
        lookbackHours,
        limit,
        language: explainLanguage,
      }),
    staleTime: 5 * 60 * 1000,
  });

  return (
    <div className="mg-card flex flex-col min-h-[280px]">
      <div className="flex items-center gap-2 mb-5">
        <div className="w-8 h-8 rounded-lg bg-violet-500/10 flex items-center justify-center text-violet-400">
          <Sparkles className="w-4 h-4" />
        </div>
        <div className="flex flex-col">
          <p className="text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">
            {t("aiExplain") || "AI Explanation (DeepSeek)"}
          </p>
          {explainQuery.data?.model ? (
            <span className="text-[10px] text-[var(--mg-text-muted)]">
              {explainQuery.data.provider} · {explainQuery.data.model}
            </span>
          ) : null}
        </div>
      </div>

      {!sentiment && (
        <p className="text-xs text-[var(--mg-text-secondary)]">
          {t("aiExplainWaiting") || "Run analysis to generate an AI explanation."}
        </p>
      )}

      {explainQuery.isLoading && (
        <div className="flex-1 space-y-3">
          <div className="h-4 w-3/4 animate-pulse rounded bg-[var(--mg-bg-subtle)]" />
          <div className="h-4 w-full animate-pulse rounded bg-[var(--mg-bg-subtle)]" />
          <div className="h-4 w-5/6 animate-pulse rounded bg-[var(--mg-bg-subtle)]" />
        </div>
      )}

      {explainQuery.error && (
        <p className="text-xs text-rose-400">
          {t("aiExplainFailed") || "Could not generate AI explanation for"}{" "}
          <span className="font-bold">{ticker}</span>.
        </p>
      )}

      {explainQuery.data?.explanation ? (
        <div className="prose prose-invert prose-sm max-w-none text-[var(--mg-text-secondary)] [&_h1]:text-[var(--mg-text-primary)] [&_h2]:text-[var(--mg-text-primary)] [&_h3]:text-[var(--mg-text-primary)] [&_strong]:text-[var(--mg-text-primary)] [&_li]:text-sm [&_p]:text-sm [&_p]:leading-relaxed">
          <ReactMarkdown remarkPlugins={[remarkGfm]}>{explainQuery.data.explanation}</ReactMarkdown>
        </div>
      ) : null}
    </div>
  );
}
