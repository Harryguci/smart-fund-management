"use client";

import * as React from "react";
import {
  useFundRagDocuments,
  useFundRagQuery,
  useFundRagUpload,
} from "@/features/admin-ops/queries/use-fund-rag";
import { AiLabel } from "@/features/admin-ops/components/ai-label";

type FundRagPanelProps = {
  fundId: string;
  fundName: string;
};

export function FundRagPanel({ fundId, fundName }: FundRagPanelProps) {
  const [question, setQuestion] = React.useState("");
  const documentsQuery = useFundRagDocuments(fundId);
  const ragMutation = useFundRagQuery(fundId);
  const uploadMutation = useFundRagUpload(fundId);

  const handleSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    const trimmed = question.trim();
    if (!trimmed || ragMutation.isPending) return;
    ragMutation.mutate(trimmed);
  };

  return (
    <div className="space-y-3 rounded-lg border bg-white p-4 shadow-sm">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
            Ask about this fund
          </p>
          <p className="text-xs text-slate-600">
            AI-assisted answers based on indexed documents for{" "}
            <span className="font-semibold">{fundName}</span>.
          </p>
        </div>
        <AiLabel />
      </div>
      <form onSubmit={handleSubmit} className="space-y-2">
        <textarea
          className="w-full rounded-md border border-slate-300 px-2 py-1 text-sm shadow-sm focus:border-slate-500 focus:outline-none focus:ring-1 focus:ring-slate-500"
          rows={3}
          value={question}
          onChange={(e) => setQuestion(e.target.value)}
          placeholder='e.g. "Summarize the main risk factors for this fund."'
        />
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="submit"
            className="inline-flex items-center rounded-md bg-slate-900 px-3 py-1 text-xs font-medium text-white hover:bg-slate-800 disabled:opacity-60"
            disabled={!question.trim() || ragMutation.isPending}
          >
            {ragMutation.isPending ? "Asking…" : "Ask"}
          </button>
          {ragMutation.isError && (
            <span className="text-xs text-rose-600">Failed to load AI answer. Please try again.</span>
          )}
        </div>
      </form>
      <div className="flex flex-wrap items-center gap-2">
        <label className="cursor-pointer rounded-md border border-slate-300 px-2 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50">
          Upload PDF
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
        {uploadMutation.isPending && (
          <span className="text-xs text-slate-500">Uploading...</span>
        )}
        {uploadMutation.isError && (
          <span className="text-xs text-rose-600">
            {uploadMutation.error instanceof Error
              ? uploadMutation.error.message
              : "Upload failed"}
          </span>
        )}
      </div>
      {documentsQuery.data && documentsQuery.data.length > 0 && (
        <div className="space-y-1 rounded-md bg-slate-50 p-2">
          <p className="text-[11px] font-medium uppercase tracking-wide text-slate-500">
            Indexed documents
          </p>
          <ul className="space-y-0.5 text-xs text-slate-600">
            {documentsQuery.data.slice(0, 3).map((doc) => (
              <li key={doc.documentId}>
                <span className="font-medium">{doc.title}</span>{" "}
                <span className="text-slate-400">({doc.docType})</span>
              </li>
            ))}
            {documentsQuery.data.length > 3 && (
              <li className="text-[11px] text-slate-500">
                +{documentsQuery.data.length - 3} more…
              </li>
            )}
          </ul>
        </div>
      )}
      {ragMutation.data && (
        <div className="space-y-2 rounded-md bg-slate-50 p-3 text-sm text-slate-700">
          <p className="text-[11px] font-semibold uppercase tracking-wide text-slate-500">
            AI-assisted answer
          </p>
          <p>{ragMutation.data.answer}</p>
          {ragMutation.data.sources?.length ? (
            <details className="mt-2 text-xs text-slate-600">
              <summary className="cursor-pointer text-[11px] font-medium uppercase tracking-wide text-slate-500">
                Sources
              </summary>
              <ul className="mt-1 space-y-1">
                {ragMutation.data.sources.map((source, index) => (
                  <li key={`${source.documentId}-${index}`}>
                    <span className="font-medium">{source.title}</span>{" "}
                    <span className="text-slate-400">(p. {source.page})</span> –{" "}
                    <span className="text-slate-600">{source.snippet}</span>
                  </li>
                ))}
              </ul>
            </details>
          ) : null}
        </div>
      )}
    </div>
  );
}

