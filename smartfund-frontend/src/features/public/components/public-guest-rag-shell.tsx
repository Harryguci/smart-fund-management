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
import type { PublicRagStats } from "@/lib/api/public-rag";
import type { ChatConversation, ChatMessage } from "@/lib/api/rag-types";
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
            content:
              error instanceof Error
                ? error.message
                : "Không thể kết nối trợ lý. Vui lòng thử lại.",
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
      data-theme="light"
      className={`flex overflow-hidden bg-[linear-gradient(180deg,#f8fafc_0%,#eef2f7_45%,#f0f4f9_100%)] text-slate-800 ${
        embedded ? "h-[min(75vh,720px)] min-h-[520px]" : "h-screen"
      }`}
    >
      {/* Sidebar */}
      <aside
        className={`${
          sidebarOpen ? "w-[280px]" : "w-0"
        } shrink-0 overflow-hidden border-r border-slate-200/80 bg-white/90 transition-[width] duration-200`}
      >
        <div className="flex h-full w-[280px] flex-col">
          <div className="flex items-center justify-between px-4 py-4">
            <Link href="/" className="flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-gradient-to-br from-blue-500 via-violet-500 to-emerald-400 text-white shadow-md">
                <Sparkles className="h-4 w-4" />
              </div>
              <span className="text-sm font-semibold text-slate-800">SmartFund</span>
            </Link>
            <button
              type="button"
              onClick={() => setSidebarOpen(false)}
              className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100"
              aria-label="Thu gọn thanh bên"
            >
              <PanelLeftClose className="h-4 w-4" />
            </button>
          </div>

          <div className="px-3">
            <button
              type="button"
              onClick={handleNewChat}
              className="flex w-full items-center gap-2 rounded-full border border-slate-200 bg-slate-50 px-4 py-2.5 text-sm font-medium text-slate-700 transition-colors hover:bg-slate-100"
            >
              <MessageSquarePlus className="h-4 w-4" />
              Trò chuyện mới
            </button>
          </div>

          <div className="mt-4 px-4">
            <p className="text-[10px] font-semibold uppercase tracking-[0.2em] text-slate-400">
              Cơ sở tri thức
            </p>
            {fundsQuery.isLoading ? (
              <p className="mt-2 text-xs text-slate-500">Đang tải quỹ…</p>
            ) : noFunds ? (
              <p className="mt-2 text-xs leading-5 text-slate-500">
                Đang chờ tài liệu quỹ được lập chỉ mục…
              </p>
            ) : (
              <select
                value={fundId}
                onChange={(e) => setFundId(e.target.value)}
                className="mt-2 w-full rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs font-medium text-slate-700 focus:border-blue-400 focus:outline-none focus:ring-2 focus:ring-blue-100"
              >
                {funds.map((f) => (
                  <option key={f.fundId} value={f.fundId}>
                    {fundLabel(f.fundId)} · {f.documentCount} tài liệu
                  </option>
                ))}
              </select>
            )}
          </div>

          <div className="mt-5 flex-1 overflow-y-auto px-3">
            <p className="px-1 text-[10px] font-semibold uppercase tracking-[0.2em] text-slate-400">
              Gần đây
            </p>
            <div className="mt-2 space-y-1">
              {conversations.length === 0 ? (
                <p className="px-2 py-2 text-xs text-slate-400">Chưa có hội thoại</p>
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
                        ? "bg-slate-100 font-medium text-slate-800"
                        : "text-slate-600 hover:bg-slate-50"
                    }`}
                  >
                    {conv.title}
                  </button>
                ))
              )}
            </div>
          </div>

          <div className="border-t border-slate-200 p-4">
            <div className="flex items-center gap-3 rounded-2xl bg-slate-50 px-3 py-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-full bg-slate-200 text-slate-600">
                <UserRound className="h-4 w-4" />
              </div>
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-semibold text-slate-800">Khách</p>
                <p className="text-[10px] text-slate-500">Hỏi đáp tài liệu công khai</p>
              </div>
            </div>
            <div className="mt-3 flex gap-2">
              <Link
                href="/auth/signin"
                className="flex-1 rounded-xl border border-slate-200 bg-white px-3 py-2 text-center text-xs font-semibold text-slate-700 hover:bg-slate-50"
              >
                Đăng nhập
              </Link>
              <Link
                href="/auth/register"
                className="flex-1 rounded-xl bg-slate-900 px-3 py-2 text-center text-xs font-semibold text-white hover:bg-slate-800"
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
                className="rounded-lg p-2 text-slate-500 hover:bg-white/80"
                aria-label="Mở thanh bên"
              >
                <PanelLeftOpen className="h-4 w-4" />
              </button>
            )}
            <button
              type="button"
              className="rounded-lg p-2 text-slate-500 hover:bg-white/80 lg:hidden"
              onClick={() => setSidebarOpen((v) => !v)}
              aria-label="Bật/tắt menu"
            >
              <Menu className="h-4 w-4" />
            </button>
            <div className="hidden items-center gap-2 sm:flex">
              <span
                className={`h-2 w-2 rounded-full ${aiReady ? "bg-emerald-500" : "bg-amber-400"}`}
              />
              <span className="text-xs font-medium text-slate-500">
                {aiReady ? "AI sẵn sàng" : "Đang khởi động"}
              </span>
              {stats && (
                <span className="text-xs text-slate-400">
                  · {stats.indexedDocuments} tài liệu · {stats.indexedFunds} quỹ
                </span>
              )}
            </div>
          </div>
          <p className="truncate text-sm font-medium text-slate-600">
            {agentTitle ?? "Trợ lý AI Tài chính (RAG)"}
          </p>
        </header>

        <div className="flex flex-1 flex-col overflow-hidden">
          {!hasMessages ? (
            <div className="flex flex-1 flex-col items-center justify-center px-4 pb-8">
              <div className="mb-6 flex h-14 w-14 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-500 via-violet-500 to-emerald-400 text-white shadow-lg">
                <Bot className="h-7 w-7" />
              </div>
              <h1 className="max-w-2xl text-center text-3xl font-normal tracking-tight text-slate-800 sm:text-4xl">
                Xin chào, bạn muốn tìm hiểu gì về SmartFund?
              </h1>
              <p className="mt-3 max-w-lg text-center text-sm text-slate-500">
                Đặt câu hỏi về tài liệu quỹ đã lập chỉ mục với tư cách khách. Đăng nhập để nhận câu
                trả lời theo danh mục và tải tài liệu lên.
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
                    <div className="flex items-center gap-2 text-sm text-slate-500">
                      <Loader2 className="h-4 w-4 animate-spin" />
                      Đang tra cứu tài liệu…
                    </div>
                  )}
                  <div ref={messagesEndRef} />
                </div>
              </div>
              <div className="border-t border-slate-200/80 bg-white/50 px-4 py-4 backdrop-blur-sm sm:px-8">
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
    <div className="mt-6 w-full max-w-lg rounded-2xl border border-slate-200 bg-white/90 px-5 py-4 text-left shadow-sm">
      <p className="text-sm font-medium text-slate-800">
        Cơ sở tri thức chưa sẵn sàng cho khách
      </p>
      <p className="mt-2 text-xs leading-6 text-slate-600">
        Trợ lý đang chạy nhưng chưa có PDF quỹ công khai nào được lập chỉ mục
        {indexedDocuments === 0 ? " (0 tài liệu trong danh mục)" : ""}. Câu hỏi của khách chỉ được
        trả lời từ tài liệu quỹ đã tải lên.
      </p>
      <ol className="mt-3 list-decimal space-y-1.5 pl-4 text-xs leading-6 text-slate-600">
        <li>
          Đăng nhập quản trị tài chính và mở{" "}
          <Link href="/auth/signin" className="font-semibold text-blue-700 hover:underline">
            RAG Tài chính
          </Link>{" "}
          tại <span className="font-mono text-[10px]">/admin/ai/rag</span> để tải PDF cho quỹ.
        </li>
        <li>
          Chờ trạng thái tài liệu là <strong>sẵn sàng</strong> (worker xử lý).
        </li>
        <li>Làm mới trang — quỹ sẽ xuất hiện trong danh sách chọn.</li>
      </ol>
      {aiReady && (
        <p className="mt-3 text-[11px] text-slate-500">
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
    <div className="rounded-[28px] border border-slate-200 bg-white px-3 py-2 shadow-[0_8px_30px_rgba(15,23,42,0.06)]">
      <div className="flex items-end gap-2">
        <textarea
          ref={textareaRef}
          rows={1}
          value={question}
          onChange={(e) => onQuestionChange(e.target.value)}
          onKeyDown={onKeyDown}
          placeholder="Hỏi SmartFund…"
          disabled={disabled}
          className="max-h-[120px] min-h-[44px] flex-1 resize-none bg-transparent px-2 py-2.5 text-sm text-slate-800 placeholder:text-slate-400 focus:outline-none disabled:opacity-50"
        />
        <div className="relative mb-1 shrink-0">
          <select
            value={language}
            onChange={(e) => onLanguageChange(e.target.value)}
            className="appearance-none rounded-full border border-slate-200 bg-slate-50 py-1.5 pl-3 pr-7 text-xs font-semibold text-slate-600 focus:border-blue-400 focus:outline-none"
          >
            <option value="vi">VI</option>
            <option value="en">EN</option>
          </select>
          <ChevronDown className="pointer-events-none absolute right-2 top-1/2 h-3 w-3 -translate-y-1/2 text-slate-400" />
        </div>
        <button
          type="button"
          onClick={onSubmit}
          disabled={!canSend}
          className="mb-1 flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-slate-900 text-white transition-opacity hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-30"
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
