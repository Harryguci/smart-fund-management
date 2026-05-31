"use client";

import * as React from "react";
import { Send, Paperclip, Loader2 } from "lucide-react";

type RagChatInputProps = {
  question: string;
  onQuestionChange: (value: string) => void;
  language: string;
  onLanguageChange: (value: string) => void;
  onSubmit: () => void;
  isPending: boolean;
  onFileUpload: (file: File) => void;
  isUploadPending: boolean;
  disabled?: boolean;
  placeholder?: string;
};

export function RagChatInput({
  question,
  onQuestionChange,
  language,
  onLanguageChange,
  onSubmit,
  isPending,
  onFileUpload,
  isUploadPending,
  disabled = false,
  placeholder = "Ask a question about fund documents...",
}: RagChatInputProps) {
  const textareaRef = React.useRef<HTMLTextAreaElement>(null);
  const fileInputRef = React.useRef<HTMLInputElement>(null);

  // Auto-resize textarea
  React.useEffect(() => {
    const ta = textareaRef.current;
    if (ta) {
      ta.style.height = "auto";
      ta.style.height = `${Math.min(ta.scrollHeight, 160)}px`;
    }
  }, [question]);

  const handleKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === "Enter" && !e.shiftKey) {
      e.preventDefault();
      onSubmit();
    }
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const f = e.target.files?.[0];
    if (f) {
      onFileUpload(f);
    }
    e.target.value = "";
  };

  const isSubmitDisabled = disabled || !question.trim() || isPending;

  return (
    <div className="border-t border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] backdrop-blur-sm px-4 py-3">
      <div className="flex items-end gap-2 max-w-4xl mx-auto">
        {/* File upload button */}
        <button
          type="button"
          onClick={() => fileInputRef.current?.click()}
          disabled={disabled || isUploadPending}
          className="shrink-0 w-9 h-9 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] flex items-center justify-center text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:border-[var(--mg-border-strong)] transition-all disabled:opacity-40"
          title="Upload PDF document"
        >
          {isUploadPending ? (
            <Loader2 className="w-4 h-4 animate-spin" />
          ) : (
            <Paperclip className="w-4 h-4" />
          )}
        </button>
        <input
          ref={fileInputRef}
          type="file"
          accept=".pdf"
          className="sr-only"
          onChange={handleFileChange}
        />

        {/* Language toggle */}
        <div className="shrink-0 flex items-center gap-0.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)] p-0.5 my-auto">
          <button
            type="button"
            onClick={() => onLanguageChange("en")}
            className={`px-2 py-1 text-[9px] font-black uppercase tracking-widest rounded-md transition-all ${
              language === "en"
                ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)] shadow-sm"
                : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
            }`}
          >
            EN
          </button>
          <button
            type="button"
            onClick={() => onLanguageChange("vi")}
            className={`px-2 py-1 text-[9px] font-black uppercase tracking-widest rounded-md transition-all ${
              language === "vi"
                ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)] shadow-sm"
                : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
            }`}
          >
            VI
          </button>
        </div>

        {/* Text input */}
        <div className="flex-1 relative flex align-center">
          <textarea
            ref={textareaRef}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2.5 pr-12 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all resize-none shadow-inner"
            value={question}
            onChange={(e) => onQuestionChange(e.target.value)}
            onKeyDown={handleKeyDown}
            placeholder={placeholder}
            disabled={disabled}
            rows={1}
          />
        </div>

        {/* Send button */}
        <button
          type="button"
          onClick={onSubmit}
          disabled={isSubmitDisabled}
          className="shrink-0 w-9 h-9 rounded-lg bg-[var(--mg-accent-start)] flex items-center justify-center text-[var(--mg-text-primary)] hover:opacity-90 transition-all disabled:opacity-30 disabled:cursor-not-allowed shadow-[0_2px_8px_var(--mg-accent-glow)]"
        >
          {isPending ? (
            <Loader2 className="w-4 h-4 animate-spin" />
          ) : (
            <Send className="w-4 h-4" />
          )}
        </button>
      </div>
    </div>
  );
}
