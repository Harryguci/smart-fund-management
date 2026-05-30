"use client";

import * as React from "react";
import Link from "next/link";
import {
  Bot,
  ChevronDown,
  Loader2,
  Menu,
  MessageSquarePlus,
  PanelLeftClose,
  PanelLeftOpen,
  Send,
  Sparkles,
  UserRound,
} from "lucide-react";
import { RagChatMessage } from "@/features/admin-ops/components/rag-chat-message";
import { useGuestRagFunds, useGuestRagQuery } from "@/features/public/queries/use-guest-rag";
import { ApiError } from "@/lib/api/errors";
import type { PublicRagStats } from "@/lib/api/public-rag";
import type { ChatConversation, ChatMessage, FundRagQueryContext } from "@/lib/api/rag-types";
import { ThemeToggle } from "@/components/theme-toggle";
import { formatChatbotDisplayText } from "@/lib/format-chatbot-display-text";
import { randomId } from "@/lib/random-id";

const STORAGE_KEY = "smartfund-guest-rag-conversations";
const LANGUAGE_STORAGE_KEY = "smartfund-guest-rag-language";

type PublicGuestRagShellProps = {
  stats: PublicRagStats | null;
  agentTitle?: string;
  initialFunds?: Array<{ fundId: string; documentCount: number }>;
  /** Nhúng trong trang landing thay vì toàn màn hình */
  embedded?: boolean;
};

function fundLabel(fundId: string): string {
  return fundId;
}

function getGuestRagErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError && (error.status === 502 || error.status === 503)) {
    return "Dịch vụ AI tạm thời không khả dụng. Vui lòng thử lại sau.";
  }
  if (error instanceof Error) {
    const message = error.message?.trim();
    if (message) {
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

function loadConversations(): ChatConversation[] {
  if (typeof window === "undefined") return [];
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const parsed = JSON.parse(raw) as ChatConversation[];
    return Array.isArray(parsed) ? parsed : [];
  } catch {
    return [];
  }
}

function saveConversations(conversations: ChatConversation[]) {
  if (typeof window === "undefined") return;
  localStorage.setItem(STORAGE_KEY, JSON.stringify(conversations));
}

function createConversation(title: string): ChatConversation {
  const now = new Date().toISOString();
  return {
    id: randomId(),
    title,
    messages: [],
    createdAt: now,
    updatedAt: now,
  };
}

export function PublicGuestRagShell({
  stats,
  agentTitle,
  initialFunds = [],
  embedded = false,
}: PublicGuestRagShellProps) {
  const aiReady = stats?.aiReady ?? false;
  const fundsQuery = useGuestRagFunds(true, aiReady);
  const funds = fundsQuery.data?.length ? fundsQuery.data : initialFunds;

  const [sidebarOpen, setSidebarOpen] = React.useState(!embedded);
  const [conversations, setConversations] = React.useState<ChatConversation[]>([]);
  const [activeId, setActiveId] = React.useState<string | null>(null);
  const [question, setQuestion] = React.useState("");
  const [fundId, setFundId] = React.useState("");
  const [language, setLanguage] = React.useState("vi");
  const messagesEndRef = React.useRef<HTMLDivElement>(null);
  const textareaRef = React.useRef<HTMLTextAreaElement>(null);

  const activeConversation = conversations.find((c) => c.id === activeId) ?? null;
  const messages = activeConversation?.messages ?? [];
  const hasMessages = messages.length > 0;

  const ragMutation = useGuestRagQuery(fundId || undefined);

  const queryContext = React.useMemo((): FundRagQueryContext | undefined => {
    if (!fundId) return undefined;
    return {
      view: "public",
      fundName: fundLabel(fundId),
    };
  }, [fundId]);

  React.useEffect(() => {
    setConversations(loadConversations());
    const savedLang = localStorage.getItem(LANGUAGE_STORAGE_KEY);
    if (savedLang === "en" || savedLang === "vi") {
      setLanguage(savedLang);
    }
  }, []);

  React.useEffect(() => {
    if (!fundId && funds.length > 0) {
      setFundId(funds[0].fundId);
    }
  }, [fundId, funds]);

  React.useEffect(() => {
    localStorage.setItem(LANGUAGE_STORAGE_KEY, language);
  }, [language]);

  React.useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, ragMutation.isPending]);

  React.useEffect(() => {
    const ta = textareaRef.current;
    if (!ta) return;
    ta.style.height = "auto";
    ta.style.height = `${Math.min(ta.scrollHeight, 120)}px`;
  }, [question]);

  const persistConversations = React.useCallback((next: ChatConversation[]) => {
    setConversations(next);
    saveConversations(next);
  }, []);

  const handleNewChat = () => {
    const conv = createConversation("Cuộc trò chuyện mới");
    const next = [conv, ...conversations];
    persistConversations(next);
    setActiveId(conv.id);
    setQuestion("");
  };

  const handleSubmit = () => {
    const trimmed = question.trim();
    if (!trimmed || ragMutation.isPending || !fundId) return;

    const userMessage: ChatMessage = {
      id: randomId(),
      role: "user",
      content: trimmed,
      timestamp: new Date().toISOString(),
    };

    let resolvedConvId = activeId;
    const withUser = (() => {
      const existing = activeId
        ? conversations.find((c) => c.id === activeId)
        : undefined;
      if (existing) {
        return conversations.map((c) =>
          c.id === activeId
            ? {
                ...c,
                title: c.messages.length === 0 ? trimmed.slice(0, 48) : c.title,
                messages: [...c.messages, userMessage],
                updatedAt: new Date().toISOString(),
              }
            : c,
        );
      }
      const conv = createConversation(trimmed.slice(0, 48));
      resolvedConvId = conv.id;
      setActiveId(conv.id);
      return [
        {
          ...conv,
          messages: [userMessage],
          updatedAt: new Date().toISOString(),
        },
        ...conversations,
      ];
    })();

    persistConversations(withUser);
    setQuestion("");
    const convId = resolvedConvId;

    ragMutation.mutate(
      {
        question: trimmed,
        context: queryContext,
        conversationId: convId ?? undefined,
        language,
      },
      {
        onSuccess: (answer) => {
          const assistantMessage: ChatMessage = {
            id: randomId(),
            role: "assistant",
            content: answer.answer,
            timestamp: new Date().toISOString(),
            sources: answer.sources,
            confidence: answer.confidence,
            latencyMs: answer.latencyMs,
            disclaimer: answer.disclaimer,
            conversationId: answer.conversationId,
          };
          setConversations((prev) => {
            const next = prev.map((c) =>
              c.id === convId
                ? {
                    ...c,
                    messages: [...c.messages, assistantMessage],
                    updatedAt: new Date().toISOString(),
                  }
                : c,
            );
            saveConversations(next);
            return next;
          });
        },
        onError: (error) => {
          const assistantMessage: ChatMessage = {
            id: randomId(),
            role: "assistant",
            content: getGuestRagErrorMessage(
              error,
              "Không thể kết nối trợ lý. Vui lòng thử lại.",
            ),
            timestamp: new Date().toISOString(),
          };
          setConversations((prev) => {
            const next = prev.map((c) =>
              c.id === convId
                ? {
                    ...c,
                    messages: [...c.messages, assistantMessage],
                    updatedAt: new Date().toISOString(),
                  }
                : c,
            );
            saveConversations(next);
            return next;
          });
        },
      },
    );
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === "Enter" && !e.shiftKey) {
      e.preventDefault();
      handleSubmit();
    }
  };

  const noFunds = !fundsQuery.isLoading && funds.length === 0;

  return (
    <div
      className={`flex overflow-hidden bg-[var(--mg-bg-subtle)] text-[var(--mg-text-primary)] ${
        embedded ? "h-[min(75vh,720px)] min-h-[520px]" : "h-screen"
      }`}
    >
      {/* Sidebar */}
      <aside
        className={`${
          sidebarOpen ? "w-[280px]" : "w-0"
        } shrink-0 overflow-hidden border-r border-[var(--mg-border)] bg-[var(--mg-surface)] transition-[width] duration-200`}
      >
        <div className="flex h-full w-[280px] flex-col">
          <div className="flex items-center justify-between px-4 py-4">
            <Link href="/" className="flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-gradient-to-br from-blue-500 via-violet-500 to-emerald-400 text-white shadow-md">
                <Sparkles className="h-4 w-4" />
              </div>
              <span className="text-sm font-semibold text-[var(--mg-text-primary)]">SmartFund</span>
            </Link>
            <button
              type="button"
              onClick={() => setSidebarOpen(false)}
              className="rounded-lg p-1.5 text-[var(--mg-text-muted)] hover:bg-[var(--mg-surface-hover)]"
              aria-label="Thu gọn thanh bên"
            >
              <PanelLeftClose className="h-4 w-4" />
            </button>
          </div>

          <div className="px-3">
            <button
              type="button"
              onClick={handleNewChat}
              className="flex w-full items-center gap-2 rounded-full border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2.5 text-sm font-medium text-[var(--mg-text-secondary)] transition-colors hover:bg-[var(--mg-surface-hover)]"
            >
              <MessageSquarePlus className="h-4 w-4" />
              Trò chuyện mới
            </button>
          </div>

          <div className="mt-4 px-4">
            <p className="text-[10px] font-semibold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
              Cơ sở tri thức
            </p>
            {fundsQuery.isLoading ? (
              <p className="mt-2 text-xs text-[var(--mg-text-muted)]">Đang tải quỹ…</p>
            ) : noFunds ? (
              <p className="mt-2 text-xs leading-5 text-[var(--mg-text-muted)]">
                Đang chờ tài liệu quỹ được lập chỉ mục…
              </p>
            ) : (
              <select
                value={fundId}
                onChange={(e) => setFundId(e.target.value)}
                className="mg-input mt-2 h-auto py-2 text-xs"
              >
                {funds.map((f) => (
                  <option key={f.fundId} value={f.fundId}>
                    {fundLabel(f.fundId)}
                    {f.documentCount > 0
                      ? ` · ${f.documentCount} tài liệu`
                      : " · dữ liệu ETL"}
                  </option>
                ))}
              </select>
            )}
          </div>

          <div className="mt-5 flex-1 overflow-y-auto px-3">
            <p className="px-1 text-[10px] font-semibold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
              Gần đây
            </p>
            <div className="mt-2 space-y-1">
              {conversations.length === 0 ? (
                <p className="px-2 py-2 text-xs text-[var(--mg-text-muted)]">Chưa có hội thoại</p>
              ) : (
                conversations.slice(0, 12).map((conv) => (
                  <button
                    key={conv.id}
                    type="button"
                    onClick={() => {
                      setActiveId(conv.id);
                      setQuestion("");
                    }}
                    className={`w-full truncate rounded-xl px-3 py-2 text-left text-xs transition-colors ${
                      conv.id === activeId
                        ? "bg-[var(--mg-surface-hover)] font-medium text-[var(--mg-text-primary)]"
                        : "text-[var(--mg-text-secondary)] hover:bg-[var(--mg-surface-hover)]"
                    }`}
                  >
                    {conv.title}
                  </button>
                ))
              )}
            </div>
          </div>

          <div className="border-t border-[var(--mg-border)] p-4">
            <div className="flex items-center gap-3 rounded-2xl bg-[var(--mg-bg-subtle)] px-3 py-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-full bg-[var(--mg-border)] text-[var(--mg-text-muted)]">
                <UserRound className="h-4 w-4" />
              </div>
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-semibold text-[var(--mg-text-primary)]">Khách</p>
                <p className="text-[10px] text-[var(--mg-text-muted)]">Tài liệu, ETL và tin tức</p>
              </div>
            </div>
            <div className="mt-3 flex gap-2">
              <Link
                href="/auth/signin"
                className="mg-btn-secondary flex-1 px-3 py-2 text-center text-xs"
              >
                Đăng nhập
              </Link>
              <Link
                href="/auth/register"
                className="mg-btn-primary flex-1 px-3 py-2 text-center text-xs"
              >
                Đăng ký
              </Link>
            </div>
          </div>
        </div>
      </aside>

      {/* Main */}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex items-center justify-between px-4 py-3 sm:px-6">
          <div className="flex items-center gap-2">
            {!sidebarOpen && (
              <button
                type="button"
                onClick={() => setSidebarOpen(true)}
                className="rounded-lg p-2 text-[var(--mg-text-muted)] hover:bg-[var(--mg-surface-hover)]"
                aria-label="Mở thanh bên"
              >
                <PanelLeftOpen className="h-4 w-4" />
              </button>
            )}
            <button
              type="button"
              className="rounded-lg p-2 text-[var(--mg-text-muted)] hover:bg-[var(--mg-surface-hover)] lg:hidden"
              onClick={() => setSidebarOpen((v) => !v)}
              aria-label="Bật/tắt menu"
            >
              <Menu className="h-4 w-4" />
            </button>
            <div className="hidden items-center gap-2 sm:flex">
              <span
                className={`h-2 w-2 rounded-full ${aiReady ? "bg-[var(--mg-success)]" : "bg-[var(--mg-warning)]"}`}
              />
              <span className="text-xs font-medium text-[var(--mg-text-muted)]">
                {aiReady ? "AI sẵn sàng" : "Đang khởi động"}
              </span>
              {stats && (
                <span className="text-xs text-[var(--mg-text-muted)]">
                  · {stats.indexedDocuments} tài liệu · {stats.indexedFunds} quỹ
                </span>
              )}
            </div>
          </div>
          <div className="flex items-center gap-2">
            <p className="truncate text-sm font-medium text-[var(--mg-text-secondary)]">
              {formatChatbotDisplayText(agentTitle ?? "Trợ lý AI Tài chính (Chatbot)")}
            </p>
            <div className="shrink-0 scale-90">
              <ThemeToggle />
            </div>
          </div>
        </header>

        <div className="flex flex-1 flex-col overflow-hidden">
          {!hasMessages ? (
            <div className="flex flex-1 flex-col items-center justify-center px-4 pb-8">
              <div className="mb-6 flex h-14 w-14 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-500 via-violet-500 to-emerald-400 text-white shadow-lg">
                <Bot className="h-7 w-7" />
              </div>
              <h1 className="max-w-2xl text-center text-3xl font-normal tracking-tight text-[var(--mg-text-primary)] sm:text-4xl">
                Xin chào, bạn muốn tìm hiểu gì về SmartFund?
              </h1>
              <p className="mt-3 max-w-lg text-center text-sm text-[var(--mg-text-muted)]">
                Hỏi về tài liệu quỹ, chỉ số ETL (NAV, AUM, báo cáo) và tin tài chính mới nhất. Đăng
                nhập để xem danh mục cá nhân và tải tài liệu riêng lên.
              </p>

              <div className="mt-10 w-full max-w-3xl">
                <GeminiInputBar
                  question={question}
                  onQuestionChange={setQuestion}
                  onSubmit={handleSubmit}
                  onKeyDown={handleKeyDown}
                  language={language}
                  onLanguageChange={setLanguage}
                  isPending={ragMutation.isPending}
                  disabled={!fundId || noFunds}
                  textareaRef={textareaRef}
                />
              </div>

              {noFunds && (
                <GuestKnowledgeEmptyState
                  aiReady={aiReady}
                  indexedDocuments={stats?.indexedDocuments ?? 0}
                />
              )}
            </div>
          ) : (
            <>
              <div className="flex-1 overflow-y-auto px-4 py-6 sm:px-8">
                <div className="mx-auto max-w-3xl space-y-6">
                  {messages.map((msg) => (
                    <RagChatMessage key={msg.id} message={msg} />
                  ))}
                  {ragMutation.isPending && (
                    <div className="flex items-center gap-2 text-sm text-[var(--mg-text-muted)]">
                      <Loader2 className="h-4 w-4 animate-spin" />
                      Đang tra cứu cơ sở tri thức…
                    </div>
                  )}
                  <div ref={messagesEndRef} />
                </div>
              </div>
              <div className="border-t border-[var(--mg-border)] bg-[var(--mg-surface)]/80 px-4 py-4 backdrop-blur-sm sm:px-8">
                <div className="mx-auto max-w-3xl">
                  <GeminiInputBar
                    question={question}
                    onQuestionChange={setQuestion}
                    onSubmit={handleSubmit}
                    onKeyDown={handleKeyDown}
                    language={language}
                    onLanguageChange={setLanguage}
                    isPending={ragMutation.isPending}
                    disabled={!fundId || noFunds}
                    textareaRef={textareaRef}
                  />
                </div>
              </div>
            </>
          )}
        </div>
      </div>
    </div>
  );
}

type GuestKnowledgeEmptyStateProps = {
  aiReady: boolean;
  indexedDocuments: number;
};

function GuestKnowledgeEmptyState({ aiReady, indexedDocuments }: GuestKnowledgeEmptyStateProps) {
  return (
    <div className="mt-6 w-full max-w-lg rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface)] px-5 py-4 text-left shadow-[var(--mg-shadow-soft)]">
      <p className="text-sm font-medium text-[var(--mg-text-primary)]">
        Chưa có quỹ trong cơ sở tri thức khách
      </p>
      <p className="mt-2 text-xs leading-6 text-[var(--mg-text-secondary)]">
        Trợ lý cần ít nhất một quỹ có tài liệu PDF công khai hoặc dữ liệu ETL (NAV, cohort,
        narrative)
        {indexedDocuments === 0 ? " — hiện chưa có tài liệu PDF nào được lập chỉ mục" : ""}.
      </p>
      <ol className="mt-3 list-decimal space-y-1.5 pl-4 text-xs leading-6 text-[var(--mg-text-secondary)]">
        <li>
          Đăng nhập quản trị tài chính và mở{" "}
          <Link
            href="/auth/signin"
            className="font-semibold text-[var(--mg-info)] hover:underline"
          >
            Chatbot tài chính
          </Link>{" "}
          tại <span className="font-mono text-[10px]">/admin/ai/rag</span> để tải PDF cho quỹ.
        </li>
        <li>
          Chờ trạng thái tài liệu là <strong>sẵn sàng</strong> (worker xử lý).
        </li>
        <li>Làm mới trang — quỹ sẽ xuất hiện trong danh sách chọn.</li>
      </ol>
      {aiReady && (
        <p className="mt-3 text-[11px] text-[var(--mg-text-muted)]">
          Đang kiểm tra tài liệu mới mỗi vài giây…
        </p>
      )}
    </div>
  );
}

type GeminiInputBarProps = {
  question: string;
  onQuestionChange: (value: string) => void;
  onSubmit: () => void;
  onKeyDown: (e: React.KeyboardEvent<HTMLTextAreaElement>) => void;
  language: string;
  onLanguageChange: (value: string) => void;
  isPending: boolean;
  disabled?: boolean;
  textareaRef: React.RefObject<HTMLTextAreaElement | null>;
};

function GeminiInputBar({
  question,
  onQuestionChange,
  onSubmit,
  onKeyDown,
  language,
  onLanguageChange,
  isPending,
  disabled,
  textareaRef,
}: GeminiInputBarProps) {
  const canSend = question.trim().length > 0 && !isPending && !disabled;

  return (
    <div className="rounded-[28px] border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 shadow-[var(--mg-shadow-soft)]">
      <div className="flex items-end gap-2">
        <textarea
          ref={textareaRef}
          rows={1}
          value={question}
          onChange={(e) => onQuestionChange(e.target.value)}
          onKeyDown={onKeyDown}
          placeholder="Hỏi SmartFund…"
          disabled={disabled}
          className="max-h-[120px] min-h-[44px] flex-1 resize-none bg-transparent px-2 py-2.5 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:outline-none disabled:opacity-50"
        />
        <div className="relative mb-1 shrink-0">
          <select
            value={language}
            onChange={(e) => onLanguageChange(e.target.value)}
            className="appearance-none rounded-full border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] py-1.5 pl-3 pr-7 text-xs font-semibold text-[var(--mg-text-secondary)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:shadow-[var(--mg-focus-ring)]"
          >
            <option value="vi">VI</option>
            <option value="en">EN</option>
          </select>
          <ChevronDown className="pointer-events-none absolute right-2 top-1/2 h-3 w-3 -translate-y-1/2 text-[var(--mg-text-muted)]" />
        </div>
        <button
          type="button"
          onClick={onSubmit}
          disabled={!canSend}
          className="mb-1 flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-[var(--mg-text-primary)] text-[var(--mg-text-inverse)] transition-opacity hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-30"
          aria-label="Gửi tin nhắn"
        >
          {isPending ? (
            <Loader2 className="h-4 w-4 animate-spin" />
          ) : (
            <Send className="h-4 w-4" />
          )}
        </button>
      </div>
    </div>
  );
}
