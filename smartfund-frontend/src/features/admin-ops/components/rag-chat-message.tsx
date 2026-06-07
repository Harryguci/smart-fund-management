"use client";

import * as React from "react";
import type { ChatMessage as ChatMessageType } from "@/lib/api/admin/types";
import { Bot, User, ChevronDown, ChevronUp, Copy, Check } from "lucide-react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";

type RagChatMessageProps = {
  message: ChatMessageType;
};

export function RagChatMessage({ message }: RagChatMessageProps) {
  const isUser = message.role === "user";
  const [sourcesOpen, setSourcesOpen] = React.useState(false);
  const [copied, setCopied] = React.useState(false);
  const isExternalSource = (sourceType?: string) =>
    sourceType === "web" || sourceType === "news";

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(message.content);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // fallback
    }
  };

  const timeStr = new Date(message.timestamp).toLocaleTimeString([], {
    hour: "2-digit",
    minute: "2-digit",
  });

  return (
    <div className={`flex gap-3 ${isUser ? "flex-row-reverse" : ""}`}>
      {/* Avatar */}
      <div
        className={`w-8 h-8 rounded-xl shrink-0 flex items-center justify-center border ${
          isUser
            ? "bg-[var(--mg-accent-start)]/20 border-[var(--mg-accent-start)]/30 text-[var(--mg-accent-start)]"
            : "bg-emerald-500/20 border-emerald-500/30 text-emerald-400"
        }`}
      >
        {isUser ? <User className="w-4 h-4" /> : <Bot className="w-4 h-4" />}
      </div>

      {/* Bubble */}
      <div
        className={`max-w-[80%] ${isUser ? "items-end" : "items-start"} flex flex-col`}
      >
        <div
          className={`rounded-2xl px-4 py-3 text-sm leading-relaxed tracking-tight break-words prose prose-sm max-w-none ${
            isUser
              ? "bg-[var(--mg-accent-start)]/15 border border-[var(--mg-accent-start)]/25 text-[var(--mg-text-primary)] rounded-tr-md"
              : "bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] text-[var(--mg-text-secondary)] rounded-tl-md"
          }`}
        >
          {isUser ? (
            message.content
          ) : (
            <ReactMarkdown
              remarkPlugins={[remarkGfm]}
              components={{
                p: ({ children }) => (
                  <p className="mb-2 last:mb-0 leading-relaxed">{children}</p>
                ),
                ul: ({ children }) => (
                  <ul className="list-disc pl-5 mb-2 space-y-1">{children}</ul>
                ),
                ol: ({ children }) => (
                  <ol className="list-decimal pl-5 mb-2 space-y-1">
                    {children}
                  </ol>
                ),
                li: ({ children }) => (
                  <li className="text-[var(--mg-text-secondary)]">
                    {children}
                  </li>
                ),
                strong: ({ children }) => (
                  <strong className="font-bold text-[var(--mg-text-primary)]">{children}</strong>
                ),
                em: ({ children }) => (
                  <em className="italic text-[var(--mg-text-secondary)]">{children}</em>
                ),
                h1: ({ children }) => (
                  <h1 className="text-base font-bold text-[var(--mg-text-primary)] mb-2 mt-3 first:mt-0">
                    {children}
                  </h1>
                ),
                h2: ({ children }) => (
                  <h2 className="text-sm font-bold text-[var(--mg-text-primary)] mb-2 mt-3 first:mt-0">
                    {children}
                  </h2>
                ),
                h3: ({ children }) => (
                  <h3 className="text-[13px] font-bold text-[var(--mg-text-primary)] mb-1.5 mt-2.5 first:mt-0">
                    {children}
                  </h3>
                ),
                code: ({ className, children, ...props }) => {
                  const isInline = !className;
                  if (isInline) {
                    return (
                      <code
                        className="px-1.5 py-0.5 rounded bg-[var(--mg-border)] text-[11px] font-mono text-[var(--mg-accent-start)]"
                        {...props}
                      >
                        {children}
                      </code>
                    );
                  }
                  return (
                    <pre className="overflow-x-auto rounded-lg mg-overlay-scrim border border-[var(--mg-border)] p-3 mb-2 mt-1">
                      <code
                        className="text-[11px] font-mono leading-relaxed text-[var(--mg-text-secondary)]"
                        {...props}
                      >
                        {children}
                      </code>
                    </pre>
                  );
                },
                pre: ({ children }) => <div className="mb-2">{children}</div>,
                blockquote: ({ children }) => (
                  <blockquote className="border-l-2 border-[var(--mg-accent-start)]/40 pl-3 italic text-[var(--mg-text-muted)] mb-2">
                    {children}
                  </blockquote>
                ),
                a: ({ href, children }) => (
                  <a
                    href={href}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] underline underline-offset-2 transition-colors"
                  >
                    {children}
                  </a>
                ),
                hr: () => <hr className="border-[var(--mg-border)] my-3" />,
                table: ({ children }) => (
                  <div className="overflow-x-auto mb-2">
                    <table className="min-w-full border-collapse border border-[var(--mg-border)] text-[11px]">
                      {children}
                    </table>
                  </div>
                ),
                thead: ({ children }) => (
                  <thead className="bg-[var(--mg-bg-subtle)]">{children}</thead>
                ),
                th: ({ children }) => (
                  <th className="border border-[var(--mg-border)] px-2.5 py-1.5 text-left font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
                    {children}
                  </th>
                ),
                td: ({ children }) => (
                  <td className="border border-[var(--mg-border)] px-2.5 py-1.5 text-[var(--mg-text-secondary)]">
                    {children}
                  </td>
                ),
              }}
            >
              {message.content}
            </ReactMarkdown>
          )}
        </div>

        {/* Metadata row */}
        <div className="flex items-center gap-2 mt-1.5 px-1">
          <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">
            {timeStr}
          </span>

          {!isUser && (
            <>
              <button
                type="button"
                onClick={handleCopy}
                className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors"
                title="Copy response"
              >
                {copied ? (
                  <Check className="w-3 h-3 text-emerald-400" />
                ) : (
                  <Copy className="w-3 h-3" />
                )}
              </button>

              {message.confidence != null && (
                <span className="inline-flex items-center gap-1 text-[9px] font-black uppercase tracking-[0.12em]">
                  <span
                    className={`w-1.5 h-1.5 rounded-full ${
                      message.confidence >= 0.8
                        ? "bg-emerald-400"
                        : message.confidence >= 0.5
                          ? "bg-amber-400"
                          : "bg-rose-400"
                    }`}
                  />
                  {(message.confidence * 100).toFixed(0)}%
                </span>
              )}

              {message.latencyMs != null && (
                <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.12em]">
                  ⏱ {message.latencyMs}ms
                </span>
              )}
            </>
          )}
        </div>

        {/* Disclaimer */}
        {!isUser && message.disclaimer && (
          <p className="text-[10px] text-[var(--mg-text-muted)] italic border-l-2 border-[var(--mg-accent-start)]/30 pl-3 mt-2">
            {message.disclaimer}
          </p>
        )}

        {/* Sources accordion */}
        {!isUser && message.sources && message.sources.length > 0 && (
          <div className="mt-2 w-full">
            <button
              type="button"
              onClick={() => setSourcesOpen(!sourcesOpen)}
              className="flex items-center gap-1.5 text-[9px] font-black text-[var(--mg-accent-start)] uppercase tracking-[0.2em] hover:text-[var(--mg-text-primary)] transition-colors"
            >
              {sourcesOpen ? (
                <ChevronUp className="w-3 h-3" />
              ) : (
                <ChevronDown className="w-3 h-3" />
              )}
              Sources ({message.sources.length})
            </button>

            {sourcesOpen && (
              <div className="mt-2 space-y-2">
                {message.sources.slice(0, 3).map((source, index) => (
                  <div
                    key={`${source.documentId}-${index}`}
                    className="p-2.5 rounded-lg bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] text-[11px] hover:border-[var(--mg-border)] transition-colors"
                  >
                    <div className="flex items-center justify-between mb-1.5">
                      {source.url ? (
                        <a
                          href={source.url}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="font-black text-[var(--mg-text-primary)] uppercase tracking-tighter truncate max-w-[150px] text-[10px] hover:text-[var(--mg-accent-start)] transition-colors"
                          title={source.url}
                        >
                          {source.title}
                        </a>
                      ) : (
                        <span className="font-black text-[var(--mg-text-primary)] uppercase tracking-tighter truncate max-w-[150px] text-[10px]">
                          {source.title}
                        </span>
                      )}
                      <span className="text-[8px] font-bold text-[var(--mg-text-muted)] uppercase ml-2 flex-shrink-0">
                        {isExternalSource(source.sourceType)
                          ? source.displayUrl || source.url || "WEB"
                          : `PAGE ${source.page}`}
                        {source.score != null
                          ? ` • ${(source.score * 100).toFixed(0)}%`
                          : ""}
                      </span>
                    </div>
                    <p className="text-[var(--mg-text-secondary)] leading-normal italic opacity-80 text-[10px]">
                      {source.snippet.slice(0, 120)}...
                    </p>
                  </div>
                ))}
                {message.sources.length > 3 && (
                  <p className="text-[9px] text-[var(--mg-text-muted)] text-center">
                    +{message.sources.length - 3} more sources
                  </p>
                )}
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
