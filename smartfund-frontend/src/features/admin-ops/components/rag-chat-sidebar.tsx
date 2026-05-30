"use client";

import * as React from "react";
import type { ChatConversation, FundRagDocument } from "@/lib/api/admin/types";
import {
  MessageSquare,
  Plus,
  Trash2,
  FileText,
  Upload,
  AlertTriangle,
  XCircle,
  StopCircle,
  RefreshCw,
  ChevronDown,
  ChevronRight,
  History,
} from "lucide-react";

export type RagChatSidebarLabels = {
  newChat: string;
  conversationHistory: string;
  noConversations: string;
  deleteConversation: string;
  knowledgeBase: string;
  upload: string;
  uploadingPdf: string;
  noDocuments: string;
  loadingDocuments: string;
  stopProcessingTitle: string;
  deleteDocumentTitle: string;
  confirmStopProcessing: (title: string) => string;
  confirmDelete: (title: string) => string;
};

const DEFAULT_LABELS: RagChatSidebarLabels = {
  newChat: "New Chat",
  conversationHistory: "Conversation History",
  noConversations: "No conversations yet",
  deleteConversation: "Delete conversation",
  knowledgeBase: "Knowledge Base",
  upload: "UPLOAD",
  uploadingPdf: "Uploading PDF...",
  noDocuments: "No documents indexed",
  loadingDocuments: "Loading...",
  stopProcessingTitle: "Stop processing",
  deleteDocumentTitle: "Delete document",
  confirmStopProcessing: (title) =>
    `Stop processing "${title}"?\n\nThe document will be deleted.`,
  confirmDelete: (title) =>
    `Delete "${title}"?\n\nThis action cannot be undone.`,
};

type RagChatSidebarProps = {
  conversations: ChatConversation[];
  activeConversationId: string | null;
  onNewConversation: () => void;
  onSelectConversation: (id: string) => void;
  onDeleteConversation: (id: string) => void;
  documents: FundRagDocument[] | undefined;
  onUpload: (file: File) => void;
  onDelete: (documentId: string) => void;
  isUploadPending: boolean;
  isDeletePending: boolean;
  deleteVariables: string | undefined;
  documentsLoading: boolean;
  canDeleteDocument?: (doc: FundRagDocument) => boolean;
  labels?: Partial<RagChatSidebarLabels>;
};

export function RagChatSidebar({
  conversations,
  activeConversationId,
  onNewConversation,
  onSelectConversation,
  onDeleteConversation,
  documents,
  onUpload,
  onDelete,
  isUploadPending,
  isDeletePending,
  deleteVariables,
  documentsLoading,
  canDeleteDocument = () => true,
  labels: labelsProp,
}: RagChatSidebarProps) {
  const labels = { ...DEFAULT_LABELS, ...labelsProp };
  const [historyOpen, setHistoryOpen] = React.useState(true);
  const [docsOpen, setDocsOpen] = React.useState(true);
  const fileInputRef = React.useRef<HTMLInputElement>(null);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const f = e.target.files?.[0];
    if (f) onUpload(f);
    e.target.value = "";
  };

  const sortedConversations = React.useMemo(() => {
    return [...conversations].sort(
      (a, b) =>
        new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime(),
    );
  }, [conversations]);

  return (
    <aside className="w-72 shrink-0 border-r border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] flex flex-col h-full">
      {/* New Chat Button */}
      <div className="p-3 border-b border-[var(--mg-border-ghost)]">
        <button
          type="button"
          onClick={onNewConversation}
          className="w-full flex items-center justify-center gap-2 py-2 rounded-lg border border-dashed border-[var(--mg-border-strong)] text-[10px] font-black uppercase tracking-widest text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:border-[var(--mg-accent-start)]/50 hover:bg-[var(--mg-accent-start)]/5 transition-all"
        >
          <Plus className="w-3 h-3" />
          {labels.newChat}
        </button>
      </div>

      {/* Scrollable content */}
      <div className="flex-1 overflow-y-auto">
        {/* Conversation History */}
        <div className="border-b border-[var(--mg-border-ghost)]">
          <button
            type="button"
            onClick={() => setHistoryOpen(!historyOpen)}
            className="w-full flex items-center justify-between px-3 py-2.5 text-[9px] font-black uppercase tracking-widest text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors"
          >
            <div className="flex items-center gap-1.5">
              <History className="w-3 h-3" />
              {labels.conversationHistory}
            </div>
            {historyOpen ? (
              <ChevronDown className="w-3 h-3" />
            ) : (
              <ChevronRight className="w-3 h-3" />
            )}
          </button>

          {historyOpen && (
            <div className="pb-2">
              {sortedConversations.length === 0 ? (
                <p className="text-[9px] text-[var(--mg-text-muted)] px-3 py-4 text-center opacity-50 uppercase tracking-wider">
                  {labels.noConversations}
                </p>
              ) : (
                <ul className="space-y-0.5 px-2">
                  {sortedConversations.map((conv) => (
                    <li key={conv.id}>
                      <button
                        type="button"
                        onClick={() => onSelectConversation(conv.id)}
                        className={`w-full flex items-center gap-2 px-2.5 py-2 rounded-lg text-left text-[11px] transition-all group ${
                          conv.id === activeConversationId
                            ? "bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 text-[var(--mg-text-primary)]"
                            : "text-[var(--mg-text-secondary)] hover:bg-[var(--mg-surface-hover)] hover:text-[var(--mg-text-primary)] border border-transparent"
                        }`}
                      >
                        <MessageSquare className="w-3 h-3 shrink-0 opacity-50" />
                        <span className="truncate flex-1">{conv.title}</span>
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            onDeleteConversation(conv.id);
                          }}
                          className="opacity-0 group-hover:opacity-100 shrink-0 text-[var(--mg-text-muted)] hover:text-rose-400 transition-all"
                          title={labels.deleteConversation}
                        >
                          <Trash2 className="w-3 h-3" />
                        </button>
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}
        </div>

        {/* Document Management */}
        <div>
          <div className="flex items-center justify-between px-3 py-2.5">
            <button
              type="button"
              onClick={() => setDocsOpen(!docsOpen)}
              className="flex items-center gap-1.5 text-[9px] font-black uppercase tracking-widest text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors"
            >
              {docsOpen ? (
                <ChevronDown className="w-3 h-3" />
              ) : (
                <ChevronRight className="w-3 h-3" />
              )}
              <FileText className="w-3 h-3" />
              {labels.knowledgeBase}
            </button>
            <button
              type="button"
              onClick={() => fileInputRef.current?.click()}
              disabled={isUploadPending}
              className="text-[9px] font-black text-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] transition-colors flex items-center gap-1"
            >
              <Upload className="w-3 h-3" /> {labels.upload}
            </button>
            <input
              ref={fileInputRef}
              type="file"
              accept=".pdf"
              className="sr-only"
              disabled={isUploadPending}
              onChange={handleFileChange}
            />
          </div>

          {docsOpen && (
            <div className="px-2 pb-3">
              {isUploadPending && (
                <div className="flex items-center gap-2 py-2 mb-2 px-2 animate-pulse bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border-ghost)]">
                  <div className="w-1.5 h-1.5 rounded-full bg-[var(--mg-accent-start)]" />
                  <span className="text-[9px] font-bold text-[var(--mg-text-primary)] uppercase tracking-widest">
                    {labels.uploadingPdf}
                  </span>
                </div>
              )}

              {!documents || documents.length === 0 ? (
                <div className="flex flex-col items-center justify-center text-center py-6 opacity-40">
                  <FileText className="w-6 h-6 mb-1.5 text-[var(--mg-text-muted)]" />
                  <p className="text-[9px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
                    {documentsLoading ? labels.loadingDocuments : labels.noDocuments}
                  </p>
                </div>
              ) : (
                <ul className="space-y-1.5">
                  {documents.slice(0, 10).map((doc) => (
                    <li
                      key={doc.documentId}
                      className="flex items-start gap-2 group px-1.5 py-1.5 rounded-lg hover:bg-[var(--mg-bg-subtle)] transition-colors"
                    >
                      {doc.status === "failed" ? (
                        <AlertTriangle className="w-3 h-3 text-rose-400 shrink-0 mt-0.5" />
                      ) : (
                        <FileText className="w-3 h-3 text-[var(--mg-text-muted)] group-hover:text-[var(--mg-accent-start)] transition-colors shrink-0 mt-0.5" />
                      )}
                      <div className="flex flex-col min-w-0 flex-1">
                        <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] truncate leading-none mb-0.5">
                          {doc.title}
                        </span>
                        <span className="text-[8px] font-black text-[var(--mg-text-muted)] uppercase tracking-[0.05em]">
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
                      </div>
                      {canDeleteDocument(doc) ? (
                        <button
                          type="button"
                          title={
                            doc.status === "processing"
                              ? labels.stopProcessingTitle
                              : labels.deleteDocumentTitle
                          }
                          disabled={isDeletePending}
                          onClick={() => {
                            const confirmed = window.confirm(
                              doc.status === "processing"
                                ? labels.confirmStopProcessing(doc.title)
                                : labels.confirmDelete(doc.title),
                            );
                            if (confirmed) onDelete(doc.documentId);
                          }}
                          className="opacity-0 group-hover:opacity-100 transition-opacity shrink-0 mt-0.5 text-[var(--mg-text-muted)] hover:text-rose-400 disabled:opacity-30 disabled:cursor-not-allowed"
                        >
                          {isDeletePending &&
                          deleteVariables === doc.documentId ? (
                            <RefreshCw className="w-3 h-3 animate-spin" />
                          ) : doc.status === "processing" ? (
                            <StopCircle className="w-3 h-3" />
                          ) : (
                            <XCircle className="w-3 h-3" />
                          )}
                        </button>
                      ) : null}
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}
        </div>
      </div>
    </aside>
  );
}
