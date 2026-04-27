"use client";

import * as React from "react";
import {
  useFundRagDocuments,
  useFundRagQuery,
  useFundRagUpload,
  useFundRagDelete,
} from "@/features/admin-ops/queries/use-fund-rag";
import type { FundRagQueryContext } from "@/lib/api/admin/types";
import { AiLabel } from "@/features/admin-ops/components/ai-label";
import {
  FileText,
  Send,
  Upload,
  ShieldCheck,
  HelpCircle,
  RefreshCw,
  AlertTriangle,
  XCircle,
  StopCircle,
} from "lucide-react";

type FundRagPanelProps = {
  fundId: string;
  fundName: string;
  queryContext?: FundRagQueryContext;
};

export function FundRagPanel({
  fundId,
  fundName,
  queryContext,
}: FundRagPanelProps) {
  const [question, setQuestion] = React.useState("");
  const [conversationId, setConversationId] = React.useState<
    string | undefined
  >(undefined);
  const documentsQuery = useFundRagDocuments(fundId);
  const ragMutation = useFundRagQuery(fundId);
  const uploadMutation = useFundRagUpload(fundId);
  const deleteMutation = useFundRagDelete(fundId);

  const handleSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    const trimmed = question.trim();
    if (!trimmed || ragMutation.isPending) return;
    ragMutation.mutate(
      { question: trimmed, context: queryContext, conversationId },
      {
        onSuccess: (data) => {
          if (data.conversationId) {
            setConversationId(data.conversationId);
          }
        },
      },
    );
  };

  return (
    <div className="mg-card flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)]">
            <ShieldCheck className="w-5 h-5" />
          </div>
          <div>
            <h3 className="text-lg font-bold text-white tracking-tight leading-none">
              Fund Intelligence
            </h3>
            <p className="text-xs text-[var(--mg-text-muted)] mt-1.5 font-bold uppercase tracking-wider">
              AI Document Explorer - {fundName}
            </p>
          </div>
        </div>
        <AiLabel />
      </div>

      <div className="bg-white/5 p-5 rounded-2xl border border-white/5 space-y-4">
        <div className="flex items-center gap-2 mb-1">
          <HelpCircle className="w-3.5 h-3.5 text-[var(--mg-accent-start)]" />
          <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            Ask a specific question
          </span>
        </div>
        <form onSubmit={handleSubmit} className="relative">
          <textarea
            className="w-full h-28 rounded-xl border border-white/10 bg-black/30 p-4 text-sm text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all resize-none shadow-inner"
            value={question}
            onChange={(e) => setQuestion(e.target.value)}
            placeholder='e.g. "What are the primary risk factors mentioned in the latest prospectus?"'
          />
          <button
            type="submit"
            className="absolute bottom-3 right-3 mg-btn-primary py-1.5 px-4 text-xs flex items-center gap-2 shadow-[0_4px_12px_var(--mg-accent-glow)]"
            disabled={!question.trim() || ragMutation.isPending}
          >
            {ragMutation.isPending ? "Analysing..." : "Ask Assistant"}
            <Send className="w-3 h-3" />
          </button>
        </form>
        {ragMutation.isError && (
          <div className="flex items-center justify-between pl-1">
            <p className="text-xs text-rose-400 font-medium">
              {ragMutation.error?.message?.includes("503") ||
              ragMutation.error?.message?.includes("unavailable")
                ? "AI service is currently unavailable. Please ensure the RAG service is running and try again."
                : "Network error during AI inference. Please try again."}
            </p>
            <button
              type="button"
              onClick={() => {
                const trimmed = question.trim();
                if (trimmed)
                  ragMutation.mutate(
                    {
                      question: trimmed,
                      context: queryContext,
                      conversationId,
                    },
                    {
                      onSuccess: (data) => {
                        if (data.conversationId)
                          setConversationId(data.conversationId);
                      },
                    },
                  );
              }}
              className="text-[10px] font-bold text-[var(--mg-accent-start)] hover:text-white transition-colors flex items-center gap-1 ml-2 shrink-0"
            >
              <RefreshCw className="w-3 h-3" /> RETRY
            </button>
          </div>
        )}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-[240px_1fr] gap-6">
        {/* Document List */}
        <div className="space-y-4">
          <div className="flex items-center justify-between mb-1 pl-1">
            <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Knowledge Base
            </span>
            <label className="cursor-pointer text-[10px] font-black text-[var(--mg-accent-start)] hover:text-white transition-colors flex items-center gap-1">
              <Upload className="w-3 h-3" /> UPLOAD
              <input
                type="file"
                accept=".pdf"
                className="sr-only"
                disabled={uploadMutation.isPending}
                onChange={(e) => {
                  const f = e.target.files?.[0];
                  if (f) uploadMutation.mutate(f);
                  e.target.value = "";
                }}
              />
            </label>
          </div>

          <div className="bg-black/20 rounded-2xl border border-white/5 p-4 min-h-[140px] flex flex-col">
            {uploadMutation.isPending && (
              <div className="flex items-center gap-2 py-2 mb-2 px-2 animate-pulse bg-white/5 rounded-lg border border-white/5">
                <div className="w-1.5 h-1.5 rounded-full bg-[var(--mg-accent-start)]" />
                <span className="text-[10px] font-bold text-white uppercase tracking-widest">
                  Uploading PDF...
                </span>
              </div>
            )}

            {uploadMutation.isError && (
              <div className="flex items-center gap-2 py-2 mb-2 px-2 bg-rose-500/10 rounded-lg border border-rose-500/30">
                <AlertTriangle className="w-3 h-3 text-rose-400 shrink-0" />
                <span className="text-[10px] font-bold text-rose-300 uppercase tracking-widest">
                  Upload failed:{" "}
                  {uploadMutation.error?.message ?? "Unknown error"}
                </span>
              </div>
            )}

            {!documentsQuery.data || documentsQuery.data.length === 0 ? (
              <div className="flex-1 flex flex-col items-center justify-center text-center opacity-40 py-6">
                <FileText className="w-8 h-8 mb-2 text-[var(--mg-text-muted)]" />
                <p className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
                  No documents indexed
                </p>
              </div>
            ) : (
              <ul className="space-y-2.5">
                {documentsQuery.data.slice(0, 5).map((doc) => (
                  <li
                    key={doc.documentId}
                    className="flex items-start gap-2 group"
                  >
                    {doc.status === "failed" ? (
                      <AlertTriangle className="w-3.5 h-3.5 text-rose-400 shrink-0 mt-0.5" />
                    ) : (
                      <FileText className="w-3.5 h-3.5 text-[var(--mg-text-muted)] group-hover:text-[var(--mg-accent-start)] transition-colors shrink-0 mt-0.5" />
                    )}
                    <div className="flex flex-col min-w-0 flex-1">
                      <span className="text-xs font-bold text-[var(--mg-text-secondary)] truncate leading-none mb-0.5">
                        {doc.title}
                      </span>
                      <span className="text-[9px] font-black text-[var(--mg-text-muted)] uppercase tracking-[0.05em]">
                        {doc.docType} •{" "}
                        <span
                          className={
                            doc.status === "failed"
                              ? "text-rose-400"
                              : doc.status === "processing"
                                ? "text-amber-400"
                                : ""
                          }
                        >
                          {doc.status}
                        </span>
                      </span>
                      {doc.status === "failed" && doc.errorMessage && (
                        <span className="text-[9px] text-rose-400/70 mt-0.5 leading-tight">
                          {doc.errorMessage}
                        </span>
                      )}
                    </div>
                    <button
                      type="button"
                      title={
                        doc.status === "processing"
                          ? "Stop processing"
                          : "Delete document"
                      }
                      disabled={deleteMutation.isPending}
                      onClick={() => {
                        const confirmed = window.confirm(
                          doc.status === "processing"
                            ? `Stop processing "${doc.title}"?\n\nThe document will be deleted.`
                            : `Delete "${doc.title}"?\n\nThis action cannot be undone.`,
                        );
                        if (confirmed) {
                          deleteMutation.mutate(doc.documentId);
                        }
                      }}
                      className="opacity-0 group-hover:opacity-100 transition-opacity shrink-0 mt-0.5 text-[var(--mg-text-muted)] hover:text-rose-400 disabled:opacity-30 disabled:cursor-not-allowed"
                    >
                      {deleteMutation.isPending &&
                      deleteMutation.variables === doc.documentId ? (
                        <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                      ) : doc.status === "processing" ? (
                        <StopCircle className="w-3.5 h-3.5" />
                      ) : (
                        <XCircle className="w-3.5 h-3.5" />
                      )}
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>

        {/* AI Answer Box */}
        <div className="space-y-4">
          <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1 block mb-5 leading-none">
            Response Engine
          </span>

          <div className="bg-gradient-to-br from-white/5 to-black/10 rounded-2xl border border-white/10 p-5 min-h-[220px] shadow-lg">
            {!ragMutation.data && !ragMutation.isPending && (
              <div className="flex flex-col items-center justify-center h-full text-center py-10 opacity-30">
                <HelpCircle className="w-10 h-10 mb-3 text-[var(--mg-text-muted)]" />
                <p className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  Awaiting Fund Query...
                </p>
              </div>
            )}

            {ragMutation.isPending && (
              <div className="space-y-4 px-2">
                <div className="h-4 w-3/4 bg-white/5 rounded-md animate-pulse" />
                <div className="h-4 w-full bg-white/5 rounded-md animate-pulse" />
                <div className="h-4 w-5/6 bg-white/5 rounded-md animate-pulse" />
              </div>
            )}

            {ragMutation.data && (
              <div className="space-y-5">
                {/* Metadata row: confidence + latency */}
                <div className="flex items-center gap-3 flex-wrap">
                  {ragMutation.data.confidence != null && (
                    <span className="inline-flex items-center gap-1.5 text-[9px] font-black uppercase tracking-[0.12em]">
                      <span
                        className={`w-1.5 h-1.5 rounded-full ${
                          ragMutation.data.confidence >= 0.8
                            ? "bg-emerald-400"
                            : ragMutation.data.confidence >= 0.5
                              ? "bg-amber-400"
                              : "bg-rose-400"
                        }`}
                      />
                      Confidence:{" "}
                      {(ragMutation.data.confidence * 100).toFixed(0)}%
                    </span>
                  )}
                  {ragMutation.data.latencyMs != null && (
                    <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.12em]">
                      ⏱ {ragMutation.data.latencyMs}ms
                    </span>
                  )}
                </div>

                <p className="text-sm font-medium text-white leading-relaxed tracking-tight break-words">
                  {ragMutation.data.answer}
                </p>

                {ragMutation.data.disclaimer && (
                  <p className="text-[10px] text-[var(--mg-text-muted)] italic border-l-2 border-[var(--mg-accent-start)]/30 pl-3">
                    {ragMutation.data.disclaimer}
                  </p>
                )}

                {ragMutation.data.sources?.length ? (
                  <div className="pt-4 border-t border-white/5">
                    <p className="text-[9px] font-black text-[var(--mg-accent-start)] uppercase tracking-[0.2em] mb-3">
                      Verification Sources
                    </p>
                    <div className="grid grid-cols-1 gap-2">
                      {ragMutation.data.sources
                        .slice(0, 2)
                        .map((source, index) => (
                          <div
                            key={`${source.documentId}-${index}`}
                            className="p-2.5 rounded-lg bg-black/20 border border-white/5 text-[11px] hover:border-white/10 transition-colors"
                          >
                            <div className="flex items-center justify-between mb-1.5">
                              <span className="font-black text-white uppercase tracking-tighter truncate max-w-[150px]">
                                {source.title}
                              </span>
                              <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase ml-2 flex-shrink-0">
                                PAGE {source.page}
                                {source.score != null
                                  ? ` • ${(source.score * 100).toFixed(0)}%`
                                  : ""}
                              </span>
                            </div>
                            <p className="text-[var(--mg-text-secondary)] leading-normal italic opacity-80">
                              {source.snippet.slice(0, 100)}...
                            </p>
                          </div>
                        ))}
                    </div>
                  </div>
                ) : null}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
