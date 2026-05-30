"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import {
  useFundRagDocuments,
  useFundRagQuery,
  useFundRagUpload,
  useFundRagDelete,
} from "@/features/admin-ops/queries/use-fund-rag";
import type {
  FundRagQueryContext,
  ChatMessage,
  ChatConversation,
} from "@/lib/api/admin/types";
import { AiLabel } from "@/features/admin-ops/components/ai-label";
import { formatChatbotDisplayText } from "@/lib/format-chatbot-display-text";
import { RagChatSidebar } from "@/features/admin-ops/components/rag-chat-sidebar";
import { RagChatMessage } from "@/features/admin-ops/components/rag-chat-message";
import { RagChatInput } from "@/features/admin-ops/components/rag-chat-input";
import { Menu, MessageSquare, ChevronLeft } from "lucide-react";

const STORAGE_KEY_PREFIX = "rag-conversations-";
const LANGUAGE_STORAGE_KEY = "rag-language";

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

function saveConversations(
  fundId: string,
  conversations: ChatConversation[],
): void {
  try {
    localStorage.setItem(
      `${STORAGE_KEY_PREFIX}${fundId}`,
      JSON.stringify(conversations),
    );
  } catch {
    // ignore
  }
}

type FundRagPanelProps = {
  fundId: string;
  fundName: string;
  queryContext?: FundRagQueryContext;
};

function getRagErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof Error) {
    const message = error.message?.trim();
    if (message) {
      return formatChatbotDisplayText(message);
    }
  }
  return fallback;
}

export function FundRagPanel({
  fundId,
  fundName,
  queryContext,
}: FundRagPanelProps) {
  const t = useTranslations("AdminFundRag");

  // ── State ──────────────────────────────────────────
  const [question, setQuestion] = React.useState("");
  const [language, setLanguage] = React.useState(() => {
    try {
      const stored = localStorage.getItem(LANGUAGE_STORAGE_KEY);
      return stored === "en" || stored === "vi" ? stored : "vi";
    } catch {
      return "vi";
    }
  });
  const [conversations, setConversations] = React.useState<ChatConversation[]>(
    () => loadConversations(fundId),
  );
  const [activeConversationId, setActiveConversationId] = React.useState<
    string | null
  >(null);
  const [sidebarOpen, setSidebarOpen] = React.useState(true);
  const messagesEndRef = React.useRef<HTMLDivElement>(null);
  const activeConversationIdRef = React.useRef(activeConversationId);
  activeConversationIdRef.current = activeConversationId;

  // ── Hooks ──────────────────────────────────────────
  const documentsQuery = useFundRagDocuments(fundId);
  const ragMutation = useFundRagQuery(fundId);
  const uploadMutation = useFundRagUpload(fundId);
  const deleteMutation = useFundRagDelete(fundId);

  // ── Derived ────────────────────────────────────────
  const activeConversation = conversations.find(
    (c) => c.id === activeConversationId,
  );
  const messages = activeConversation?.messages ?? [];

  // ── Persist conversations when they change ─────────
  React.useEffect(() => {
    saveConversations(fundId, conversations);
  }, [fundId, conversations]);

  // ── Persist language preference when it changes ────
  React.useEffect(() => {
    try {
      localStorage.setItem(LANGUAGE_STORAGE_KEY, language);
    } catch {
      // ignore
    }
  }, [language]);

  // ── Auto-scroll to bottom ──────────────────────────
  // React.useEffect(() => {
  //   messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  // }, [messages]);

  // ── Helpers ────────────────────────────────────────
  const updateConversations = React.useCallback(
    (updater: (prev: ChatConversation[]) => ChatConversation[]) => {
      setConversations((prev) => {
        const next = updater(prev);
        saveConversations(fundId, next);
        return next;
      });
    },
    [fundId],
  );

  const getOrCreateActiveConversation = React.useCallback(() => {
    let conv = conversations.find((c) => c.id === activeConversationId);
    if (!conv) {
      const now = new Date().toISOString();
      conv = {
        id: generateId(),
        title: "New conversation",
        messages: [],
        createdAt: now,
        updatedAt: now,
      };
      setConversations((prev) => {
        const next = [...prev, conv!];
        saveConversations(fundId, next);
        return next;
      });
      setActiveConversationId(conv.id);
    }
    return conv;
  }, [conversations, activeConversationId, fundId]);

  const appendMessage = React.useCallback(
    (message: ChatMessage) => {
      // Use the ref to always have the latest activeConversationId,
      // then operate entirely inside the functional updater to avoid stale closures.
      const convId = activeConversationIdRef.current;

      setConversations((prev) => {
        const conv = prev.find((c) => c.id === convId);
        if (!conv) {
          // Auto-create a conversation if none exists
          const now = new Date().toISOString();
          const title =
            message.role === "user"
              ? message.content.slice(0, 60) +
                (message.content.length > 60 ? "..." : "")
              : "New conversation";
          const newConv: ChatConversation = {
            id: generateId(),
            title,
            messages: [message],
            createdAt: now,
            updatedAt: now,
          };
          // Schedule activeConversationId update outside the updater
          setActiveConversationId(newConv.id);
          const next = [...prev, newConv];
          saveConversations(fundId, next);
          return next;
        }

        const updated: ChatConversation = {
          ...conv,
          messages: [...conv.messages, message],
          updatedAt: new Date().toISOString(),
          title:
            conv.title === "New conversation" && message.role === "user"
              ? message.content.slice(0, 60) +
                (message.content.length > 60 ? "..." : "")
              : conv.title,
        };
        const next = prev.map((c) => (c.id === updated.id ? updated : c));
        saveConversations(fundId, next);
        return next;
      });
    },
    [fundId],
  );

  // ── Submit ─────────────────────────────────────────
  const handleSubmit = React.useCallback(() => {
    const trimmed = question.trim();
    if (!trimmed || ragMutation.isPending) return;

    const now = new Date().toISOString();
    const userMessage: ChatMessage = {
      id: generateId(),
      role: "user",
      content: trimmed,
      timestamp: now,
    };

    // Add user message
    appendMessage(userMessage);
    setQuestion("");

    // Call API
    ragMutation.mutate(
      {
        question: trimmed,
        context: queryContext,
        conversationId: activeConversation?.messages.find(
          (m) => m.conversationId,
        )?.conversationId,
        language,
      },
      {
        onSuccess: (data) => {
          const aiMessage: ChatMessage = {
            id: generateId(),
            role: "assistant",
            content: data.answer,
            timestamp: new Date().toISOString(),
            sources: data.sources,
            confidence: data.confidence,
            latencyMs: data.latencyMs,
            disclaimer: data.disclaimer,
            conversationId: data.conversationId,
          };
          appendMessage(aiMessage);
        },
        onError: (error) => {
          const errorMessage: ChatMessage = {
            id: generateId(),
            role: "assistant",
            content: getRagErrorMessage(error, t("queryError")),
            timestamp: new Date().toISOString(),
          };
          appendMessage(errorMessage);
        },
      },
    );
  }, [
    question,
    ragMutation,
    activeConversation,
    queryContext,
    language,
    appendMessage,
    t,
  ]);

  // ── Conversation management ────────────────────────
  const handleNewConversation = React.useCallback(() => {
    const now = new Date().toISOString();
    const newConv: ChatConversation = {
      id: generateId(),
      title: "New conversation",
      messages: [],
      createdAt: now,
      updatedAt: now,
    };
    setConversations((prev) => {
      const next = [...prev, newConv];
      saveConversations(fundId, next);
      return next;
    });
    setActiveConversationId(newConv.id);
  }, [fundId]);

  const handleSelectConversation = React.useCallback((id: string) => {
    setActiveConversationId(id);
  }, []);

  const handleDeleteConversation = React.useCallback(
    (id: string) => {
      setConversations((prev) => {
        const next = prev.filter((c) => c.id !== id);
        saveConversations(fundId, next);
        return next;
      });
      if (activeConversationId === id) {
        setActiveConversationId(null);
      }
    },
    [fundId, activeConversationId],
  );

  // ── Document operations ────────────────────────────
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

  // ── Render ─────────────────────────────────────────
  return (
    <div
      className="mg-card flex flex-col overflow-hidden"
      style={{ height: "calc(100vh - 280px)" }}
    >
      {/* Header */}
      <div className="flex items-center justify-between px-4 py-3 border-b border-[var(--mg-border)] shrink-0">
        <div className="flex items-center gap-3">
          <button
            type="button"
            onClick={() => setSidebarOpen(!sidebarOpen)}
            className="w-7 h-7 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] flex items-center justify-center text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:border-[var(--mg-border-strong)] transition-all"
          >
            {sidebarOpen ? (
              <ChevronLeft className="w-3.5 h-3.5" />
            ) : (
              <Menu className="w-3.5 h-3.5" />
            )}
          </button>
          <div>
            <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-primary)]">
              {t("chatbotLabel")}
            </p>
            <p className="text-[9px] text-[var(--mg-text-muted)] mt-0.5 font-bold uppercase tracking-wider">
              {fundName}
            </p>
          </div>
        </div>
        <AiLabel />
      </div>

      {/* Body: Sidebar + Chat */}
      <div className="flex flex-1 overflow-hidden">
        {/* Sidebar */}
        {sidebarOpen && (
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
          />
        )}

        {/* Main chat area */}
        <div className="flex-1 flex flex-col overflow-hidden">
          {/* Messages area */}
          <div className="flex-1 overflow-y-auto px-4 py-4 space-y-4">
            {messages.length === 0 && !ragMutation.isPending && (
              <div className="flex flex-col items-center justify-center h-full text-center opacity-30">
                <MessageSquare className="w-10 h-10 mb-3 text-[var(--mg-text-muted)]" />
                <p className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  {t("emptyTitle")}
                </p>
                <p className="text-[10px] text-[var(--mg-text-muted)] mt-1 max-w-sm">
                  {t("emptyHint")}
                </p>
              </div>
            )}

            {messages.map((msg) => (
              <RagChatMessage key={msg.id} message={msg} />
            ))}

            {/* Pending indicator */}
            {ragMutation.isPending && (
              <div className="flex gap-3">
                <div className="w-8 h-8 rounded-xl shrink-0 flex items-center justify-center border bg-emerald-500/20 border-emerald-500/30 text-emerald-400">
                  <div className="w-4 h-4 rounded-full border-2 border-emerald-400 border-t-transparent animate-spin" />
                </div>
                <div className="rounded-2xl px-4 py-3 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-tl-md">
                  <div className="flex gap-1.5">
                    <div
                      className="w-2 h-2 rounded-full bg-[var(--mg-border-strong)] animate-bounce"
                      style={{ animationDelay: "0ms" }}
                    />
                    <div
                      className="w-2 h-2 rounded-full bg-[var(--mg-border-strong)] animate-bounce"
                      style={{ animationDelay: "150ms" }}
                    />
                    <div
                      className="w-2 h-2 rounded-full bg-[var(--mg-border-strong)] animate-bounce"
                      style={{ animationDelay: "300ms" }}
                    />
                  </div>
                </div>
              </div>
            )}

            {/* Error state inline (not a message) */}
            {ragMutation.isError && messages.length > 0 && (
              <div className="flex items-center justify-between px-1">
                <p className="text-[10px] text-rose-400 font-medium">
                  {ragMutation.error?.message?.includes("503") ||
                  ragMutation.error?.message?.includes("unavailable")
                    ? t("serviceUnavailable")
                    : t("networkError")}
                </p>
                <button
                  type="button"
                  onClick={() => {
                    const lastUserMsg = [...messages]
                      .reverse()
                      .find((m) => m.role === "user");
                    if (lastUserMsg) {
                      ragMutation.mutate(
                        {
                          question: lastUserMsg.content,
                          context: queryContext,
                          conversationId: lastUserMsg.conversationId,
                          language,
                        },
                        {
                          onSuccess: (data) => {
                            const aiMessage: ChatMessage = {
                              id: generateId(),
                              role: "assistant",
                              content: data.answer,
                              timestamp: new Date().toISOString(),
                              sources: data.sources,
                              confidence: data.confidence,
                              latencyMs: data.latencyMs,
                              disclaimer: data.disclaimer,
                              conversationId: data.conversationId,
                            };
                            appendMessage(aiMessage);
                          },
                        },
                      );
                    }
                  }}
                  className="text-[9px] font-bold text-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] transition-colors flex items-center gap-1 ml-2 shrink-0"
                >
                  RETRY
                </button>
              </div>
            )}

            <div ref={messagesEndRef} />
          </div>

          {/* Input bar */}
          <RagChatInput
            question={question}
            onQuestionChange={setQuestion}
            language={language}
            onLanguageChange={setLanguage}
            onSubmit={handleSubmit}
            isPending={ragMutation.isPending}
            onFileUpload={handleFileUpload}
            isUploadPending={uploadMutation.isPending}
          />
        </div>
      </div>
    </div>
  );
}
