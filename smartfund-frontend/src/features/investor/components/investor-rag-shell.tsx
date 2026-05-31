"use client";

import * as React from "react";
import { useLocale, useTranslations } from "next-intl";
import { ChevronLeft, Loader2, Menu, MessageSquare, Sparkles, X } from "lucide-react";
import {
  RagChatSidebar,
  type RagChatSidebarLabels,
} from "@/features/admin-ops/components/rag-chat-sidebar";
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
import { formatChatbotDisplayText } from "@/lib/format-chatbot-display-text";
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
        if (parsed.detail) return formatChatbotDisplayText(parsed.detail);
      } catch {
        return formatChatbotDisplayText(message);
      }
      return formatChatbotDisplayText(message);
    }
  }
  return fallback;
}

type InvestorRagShellProps = {
  variant?: "page" | "drawer";
  onClose?: () => void;
};

export function InvestorRagShell({ variant = "page", onClose }: InvestorRagShellProps) {
  const t = useTranslations("InvestorRag");
  const locale = useLocale();
  const positionsQuery = useInvestorCertificatePositionsAllFunds();
  const isDrawer = variant === "drawer";

  const fundOptions = React.useMemo(() => {
    const positions = positionsQuery.data ?? [];
    return Array.from(new Set(positions.map((p) => p.fundId.trim()).filter(Boolean)));
  }, [positionsQuery.data]);
  const hasFundAccess = fundOptions.length > 0;
  const showNoFundAccess = !positionsQuery.isLoading && !positionsQuery.isError && !hasFundAccess;

  const [fundId, setFundId] = React.useState<string>("");
  React.useEffect(() => {
    if (!fundId && fundOptions.length > 0) {
      setFundId(fundOptions[0]);
      return;
    }
    if (fundId && !fundOptions.includes(fundId)) {
      setFundId(fundOptions[0] ?? "");
    }
  }, [fundId, fundOptions]);

  const [question, setQuestion] = React.useState("");
  const [conversations, setConversations] = React.useState<ChatConversation[]>([]);
  const [activeConversationId, setActiveConversationId] = React.useState<string | null>(null);
  const [sidebarOpen, setSidebarOpen] = React.useState(true);
  const messagesEndRef = React.useRef<HTMLDivElement>(null);
  const activeConversationIdRef = React.useRef(activeConversationId);

  React.useEffect(() => {
    activeConversationIdRef.current = activeConversationId;
  }, [activeConversationId]);

  React.useEffect(() => {
    if (fundId) {
      setConversations(loadConversations(fundId));
      setActiveConversationId(null);
      return;
    }
    setConversations([]);
    setActiveConversationId(null);
  }, [fundId]);

  React.useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [conversations, activeConversationId]);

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

  const sidebarLabels = React.useMemo(
    (): Partial<RagChatSidebarLabels> => ({
      newChat: t("newChat"),
      conversationHistory: t("conversationHistory"),
      noConversations: t("noConversations"),
      deleteConversation: t("deleteConversation"),
      knowledgeBase: t("knowledgeBase"),
      upload: t("upload"),
      uploadingPdf: t("uploadingPdf"),
      noDocuments: t("noDocuments"),
      loadingDocuments: t("loadingDocuments"),
      stopProcessingTitle: t("stopProcessingTitle"),
      deleteDocumentTitle: t("deleteDocument"),
      confirmStopProcessing: (title) => t("confirmStopProcessing", { title }),
      confirmDelete: (title) => t("confirmDelete", { title }),
    }),
    [t],
  );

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

  const backendConversationId = activeConversation?.messages.find(
    (m) => m.conversationId,
  )?.conversationId;

  const handleSubmit = () => {
    const trimmed = question.trim();
    if (!trimmed || ragMutation.isPending || !fundId || !hasFundAccess) return;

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
        conversationId: backendConversationId,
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
  };

  const handleNewConversation = React.useCallback(() => {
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
  }, [fundId, t]);

  const handleSelectConversation = React.useCallback((id: string) => {
    setActiveConversationId(id);
  }, []);

  const handleDeleteConversation = React.useCallback(
    (id: string) => {
      setConversations((prev) => {
        const next = prev.filter((c) => c.id !== id);
        if (fundId) saveConversations(fundId, next);
        return next;
      });
      if (activeConversationId === id) {
        setActiveConversationId(null);
      }
    },
    [fundId, activeConversationId],
  );

  const handleFileUpload = React.useCallback(
    (file: File) => {
      uploadMutation.mutate(file);
    },
    [uploadMutation],
  );

  const handleDeleteDocument = React.useCallback(
    (documentId: string) => {
      deleteMutation.mutate(documentId);
    },
    [deleteMutation],
  );

  const canDeleteDocument = React.useCallback(
    (doc: { docType: string }) => doc.docType === "investor_private",
    [],
  );

  const shellHeight = isDrawer ? undefined : { height: "calc(100vh - 280px)" };

  return (
    <div
      className={`flex flex-col overflow-hidden ${
        isDrawer ? "h-full min-h-0 bg-[var(--mg-surface)]" : "mg-card"
      }`}
      style={shellHeight}
    >
      <div className="flex items-center justify-between gap-3 border-b border-[var(--mg-border)] px-4 py-3 shrink-0">
        <div className="flex items-center gap-3 min-w-0 flex-1">
          <button
            type="button"
            onClick={() => setSidebarOpen(!sidebarOpen)}
            className="w-7 h-7 shrink-0 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] flex items-center justify-center text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:border-[var(--mg-border-strong)] transition-all"
            aria-label={sidebarOpen ? t("hideSidebar") : t("showSidebar")}
          >
            {sidebarOpen ? (
              <ChevronLeft className="w-3.5 h-3.5" />
            ) : (
              <Menu className="w-3.5 h-3.5" />
            )}
          </button>
          {isDrawer ? (
            <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]">
              <Sparkles className="h-4 w-4" />
            </div>
          ) : null}
          <div className="min-w-0 flex-1">
            {isDrawer ? (
              <>
                <p className="text-sm font-semibold text-[var(--mg-text-primary)] truncate">
                  {t("drawerTitle")}
                </p>
                <p className="text-xs text-[var(--mg-text-muted)] truncate">{t("drawerSubtitle")}</p>
              </>
            ) : (
              <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-primary)]">
                {t("chatbotLabel")}
              </p>
            )}
          </div>
        </div>
        <div className="flex items-center gap-2 shrink-0">
          <label className="sr-only" htmlFor="investor-rag-fund">
            {t("fundLabel")}
          </label>
          <select
            id="investor-rag-fund"
            value={fundId}
            onChange={(e) => setFundId(e.target.value)}
            disabled={positionsQuery.isLoading || !hasFundAccess}
            className="mg-input max-w-[12rem] text-xs py-1.5"
          >
            {fundOptions.map((id) => (
              <option key={id} value={id}>
                {resolveFundName(id)}
              </option>
            ))}
          </select>
          {onClose ? (
            <button
              type="button"
              onClick={onClose}
              className="rounded-lg p-2 text-[var(--mg-text-muted)] hover:bg-[var(--mg-surface-hover)] hover:text-[var(--mg-text-primary)]"
              aria-label={t("close")}
            >
              <X className="h-5 w-5" />
            </button>
          ) : null}
        </div>
      </div>

      {positionsQuery.isError ? (
        <p className="px-4 py-2 text-xs text-rose-400 shrink-0">{t("fundAccessError")}</p>
      ) : null}
      {showNoFundAccess ? (
        <p className="px-4 py-2 text-xs text-amber-300 shrink-0">{t("noFundAccess")}</p>
      ) : null}

      <div className="flex flex-1 min-h-0 overflow-hidden">
        {sidebarOpen ? (
          <RagChatSidebar
            conversations={conversations}
            activeConversationId={activeConversationId}
            onNewConversation={handleNewConversation}
            onSelectConversation={handleSelectConversation}
            onDeleteConversation={handleDeleteConversation}
            documents={documentsQuery.data}
            onUpload={handleFileUpload}
            onDelete={handleDeleteDocument}
            isUploadPending={uploadMutation.isPending}
            isDeletePending={deleteMutation.isPending}
            deleteVariables={deleteMutation.variables}
            documentsLoading={documentsQuery.isLoading}
            canDeleteDocument={canDeleteDocument}
            labels={sidebarLabels}
          />
        ) : null}

        <div className="flex flex-1 flex-col min-w-0 overflow-hidden">
          <div className="flex-1 min-h-0 overflow-y-auto px-4 py-4 space-y-4">
            {messages.length === 0 && !ragMutation.isPending ? (
              <div
                className={`flex flex-col items-center justify-center text-center ${
                  isDrawer ? "rounded-2xl border border-dashed border-[var(--mg-border)] bg-[var(--mg-surface-hover)] px-4 py-8" : "h-full opacity-30"
                }`}
              >
                {!isDrawer ? (
                  <MessageSquare className="w-10 h-10 mb-3 text-[var(--mg-text-muted)]" />
                ) : null}
                <p className="text-sm font-medium text-[var(--mg-text-primary)]">{t("emptyTitle")}</p>
                <p className="mt-2 text-xs text-[var(--mg-text-muted)] max-w-sm">{t("emptyHint")}</p>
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

          <p className="px-4 pb-1 text-[10px] text-[var(--mg-text-muted)] shrink-0">{t("disclaimer")}</p>

          <RagChatInput
            question={question}
            onQuestionChange={setQuestion}
            language={locale}
            onLanguageChange={() => {}}
            onSubmit={handleSubmit}
            isPending={ragMutation.isPending}
            onFileUpload={handleFileUpload}
            isUploadPending={uploadMutation.isPending}
            disabled={!hasFundAccess}
            placeholder={showNoFundAccess ? t("noFundAccessPlaceholder") : undefined}
          />
        </div>
      </div>
    </div>
  );
}
