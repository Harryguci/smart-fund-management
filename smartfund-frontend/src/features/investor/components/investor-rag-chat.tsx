"use client";

import * as React from "react";
import { useLocale, useTranslations } from "next-intl";
import { Loader2, Trash2 } from "lucide-react";
import { RagChatMessage } from "@/features/admin-ops/components/rag-chat-message";
import { RagChatInput } from "@/features/admin-ops/components/rag-chat-input";
import { useInvestorCertificatePositionsAllFunds } from "@/features/investor/queries/use-investor-balances";
import {
  useInvestorRagDelete,
  useInvestorRagDocuments,
  useInvestorRagQuery,
  useInvestorRagUpload,
} from "@/features/investor/queries/use-investor-rag";
import { resolveFundName } from "@/features/investor/utils/fund-name";
import { ApiError } from "@/lib/api/errors";
import type { ChatConversation, ChatMessage, FundRagQueryContext } from "@/lib/api/rag-types";

const STORAGE_KEY_PREFIX = "investor-rag-conversations-";

function generateId(): string {
  return (
    crypto.randomUUID?.() ??
    `${Date.now()}-${Math.random().toString(36).slice(2, 9)}`
  );
}

function loadConversations(fundId: string): ChatConversation[] {
  try {
    const raw = localStorage.getItem(`${STORAGE_KEY_PREFIX}${fundId}`);
    if (raw) return JSON.parse(raw) as ChatConversation[];
  } catch {
    // ignore
  }
  return [];
}

function saveConversations(fundId: string, conversations: ChatConversation[]): void {
  try {
    localStorage.setItem(`${STORAGE_KEY_PREFIX}${fundId}`, JSON.stringify(conversations));
  } catch {
    // ignore
  }
}

function getRagErrorMessage(error: unknown, fallback: string, serviceUnavailable: string): string {
  if (error instanceof ApiError && (error.status === 502 || error.status === 503)) {
    return serviceUnavailable;
  }
  if (error instanceof Error) {
    const message = error.message?.trim();
    if (message) {
      if (message.includes("502") || message.includes("503") || message.includes("unavailable")) {
        return serviceUnavailable;
      }
      try {
        const parsed = JSON.parse(message) as { detail?: string };
        if (parsed.detail) return parsed.detail;
      } catch {
        return message;
      }
      return message;
    }
  }
  return fallback;
}

type InvestorRagChatProps = {
  onClose?: () => void;
};

export function InvestorRagChat({ onClose }: InvestorRagChatProps) {
  const t = useTranslations("InvestorRag");
  const locale = useLocale();
  const positionsQuery = useInvestorCertificatePositionsAllFunds();

  const fundOptions = React.useMemo(() => {
    const positions = positionsQuery.data ?? [];
    if (positions.length > 0) {
      return positions.map((p) => p.fundId);
    }
    return ["default-fund"];
  }, [positionsQuery.data]);

  const [fundId, setFundId] = React.useState<string>("");
  React.useEffect(() => {
    if (!fundId && fundOptions.length > 0) {
      setFundId(fundOptions[0]);
    }
  }, [fundId, fundOptions]);

  const [question, setQuestion] = React.useState("");
  const [conversations, setConversations] = React.useState<ChatConversation[]>([]);
  const [activeConversationId, setActiveConversationId] = React.useState<string | null>(null);
  const messagesEndRef = React.useRef<HTMLDivElement>(null);
  const activeConversationIdRef = React.useRef(activeConversationId);
  activeConversationIdRef.current = activeConversationId;

  React.useEffect(() => {
    if (fundId) {
      setConversations(loadConversations(fundId));
      setActiveConversationId(null);
    }
  }, [fundId]);

  const documentsQuery = useInvestorRagDocuments(fundId || undefined);
  const ragMutation = useInvestorRagQuery(fundId || undefined);
  const uploadMutation = useInvestorRagUpload(fundId || undefined);
  const deleteMutation = useInvestorRagDelete(fundId || undefined);

  const activeConversation = conversations.find((c) => c.id === activeConversationId);
  const messages = activeConversation?.messages ?? [];

  const queryContext = React.useMemo((): FundRagQueryContext | undefined => {
    if (!fundId) return undefined;
    return {
      view: "holdings",
      fundName: resolveFundName(fundId),
    };
  }, [fundId]);

  const appendMessage = React.useCallback(
    (message: ChatMessage) => {
      const convId = activeConversationIdRef.current;

      setConversations((prev) => {
        const conv = prev.find((c) => c.id === convId);
        if (!conv) {
          const now = new Date().toISOString();
          const title =
            message.role === "user"
              ? message.content.slice(0, 60) + (message.content.length > 60 ? "..." : "")
              : t("newConversation");
          const newConv: ChatConversation = {
            id: generateId(),
            title,
            messages: [message],
            createdAt: now,
            updatedAt: now,
          };
          setActiveConversationId(newConv.id);
          const next = [...prev, newConv];
          if (fundId) saveConversations(fundId, next);
          return next;
        }

        const updated: ChatConversation = {
          ...conv,
          messages: [...conv.messages, message],
          updatedAt: new Date().toISOString(),
          title:
            conv.title === t("newConversation") && message.role === "user"
              ? message.content.slice(0, 60) + (message.content.length > 60 ? "..." : "")
              : conv.title,
        };
        const next = prev.map((c) => (c.id === updated.id ? updated : c));
        if (fundId) saveConversations(fundId, next);
        return next;
      });
    },
    [fundId, t],
  );

  const handleSubmit = React.useCallback(() => {
    const trimmed = question.trim();
    if (!trimmed || ragMutation.isPending || !fundId) return;

    appendMessage({
      id: generateId(),
      role: "user",
      content: trimmed,
      timestamp: new Date().toISOString(),
    });
    setQuestion("");

    ragMutation.mutate(
      {
        question: trimmed,
        context: queryContext,
        conversationId: activeConversation?.messages.find((m) => m.conversationId)?.conversationId,
        language: locale,
      },
      {
        onSuccess: (data) => {
          appendMessage({
            id: generateId(),
            role: "assistant",
            content: data.answer,
            timestamp: new Date().toISOString(),
            sources: data.sources,
            confidence: data.confidence,
            latencyMs: data.latencyMs,
            disclaimer: data.disclaimer,
            conversationId: data.conversationId,
          });
        },
        onError: (error) => {
          appendMessage({
            id: generateId(),
            role: "assistant",
            content: getRagErrorMessage(error, t("queryError"), t("serviceUnavailable")),
            timestamp: new Date().toISOString(),
          });
        },
      },
    );
  }, [
    question,
    ragMutation,
    fundId,
    activeConversation,
    queryContext,
    locale,
    appendMessage,
    t,
  ]);

  const handleNewConversation = () => {
    const now = new Date().toISOString();
    const newConv: ChatConversation = {
      id: generateId(),
      title: t("newConversation"),
      messages: [],
      createdAt: now,
      updatedAt: now,
    };
    setConversations((prev) => {
      const next = [...prev, newConv];
      if (fundId) saveConversations(fundId, next);
      return next;
    });
    setActiveConversationId(newConv.id);
  };

  const privateDocs = (documentsQuery.data ?? []).filter((d) => d.docType === "investor_private");

  return (
    <div className="flex h-full min-h-0 flex-col">
      <div className="flex flex-wrap items-center gap-3 border-b border-[var(--mg-border)] px-4 py-3">
        <label className="text-xs font-semibold text-[var(--mg-text-muted)]" htmlFor="investor-rag-fund">
          {t("fundLabel")}
        </label>
        <select
          id="investor-rag-fund"
          value={fundId}
          onChange={(e) => setFundId(e.target.value)}
          disabled={positionsQuery.isLoading || fundOptions.length === 0}
          className="mg-input min-w-[10rem] flex-1 text-sm py-1.5"
        >
          {fundOptions.map((id) => (
            <option key={id} value={id}>
              {resolveFundName(id)}
            </option>
          ))}
        </select>
        <button type="button" className="mg-btn-secondary text-xs py-1.5 px-3" onClick={handleNewConversation}>
          {t("newChat")}
        </button>
        {onClose ? (
          <button type="button" className="mg-btn-secondary text-xs py-1.5 px-3 ml-auto" onClick={onClose}>
            {t("close")}
          </button>
        ) : null}
      </div>

      {positionsQuery.isError ? (
        <p className="px-4 py-2 text-xs text-rose-400">{t("fundAccessError")}</p>
      ) : null}

      {privateDocs.length > 0 ? (
        <div className="border-b border-[var(--mg-border)] px-4 py-2 max-h-24 overflow-y-auto">
          <p className="text-[10px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)] mb-1">
            {t("yourDocuments")}
          </p>
          <ul className="space-y-1">
            {privateDocs.map((doc) => (
              <li key={doc.documentId} className="flex items-center justify-between gap-2 text-xs">
                <span className="truncate text-[var(--mg-text-secondary)]">{doc.title}</span>
                <span className="shrink-0 text-[var(--mg-text-muted)]">{doc.status}</span>
                {doc.status !== "processing" ? (
                  <button
                    type="button"
                    className="text-rose-400 hover:text-rose-300"
                    onClick={() => deleteMutation.mutate(doc.documentId)}
                    disabled={deleteMutation.isPending}
                    aria-label={t("deleteDocument")}
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </button>
                ) : null}
              </li>
            ))}
          </ul>
        </div>
      ) : null}

      <div className="flex-1 min-h-0 overflow-y-auto px-4 py-4 space-y-4">
        {messages.length === 0 ? (
          <div className="rounded-2xl border border-dashed border-[var(--mg-border)] bg-[var(--mg-surface-hover)] px-4 py-8 text-center">
            <p className="text-sm font-medium text-[var(--mg-text-primary)]">{t("emptyTitle")}</p>
            <p className="mt-2 text-xs text-[var(--mg-text-muted)]">{t("emptyHint")}</p>
          </div>
        ) : (
          messages.map((msg) => <RagChatMessage key={msg.id} message={msg} />)
        )}
        {ragMutation.isPending ? (
          <div className="flex items-center gap-2 text-xs text-[var(--mg-text-muted)]">
            <Loader2 className="h-4 w-4 animate-spin" />
            {t("thinking")}
          </div>
        ) : null}
        <div ref={messagesEndRef} />
      </div>

      <p className="px-4 pb-1 text-[10px] text-[var(--mg-text-muted)]">{t("disclaimer")}</p>

      <RagChatInput
        question={question}
        onQuestionChange={setQuestion}
        language={locale}
        onLanguageChange={() => {}}
        onSubmit={handleSubmit}
        isPending={ragMutation.isPending}
        onFileUpload={(file) => uploadMutation.mutate(file)}
        isUploadPending={uploadMutation.isPending}
      />
    </div>
  );
}