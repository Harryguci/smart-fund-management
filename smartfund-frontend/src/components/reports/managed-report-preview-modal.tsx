"use client";

import { useEffect, useMemo, useState } from "react";
import { Download, FileText, Loader2, X } from "lucide-react";
import type {
  ManagedReportAttachment,
  ManagedReportDetail,
} from "@/lib/api/managed-reports-types";

type ManagedReportPreviewModalProps = {
  open: boolean;
  report: ManagedReportDetail | null;
  selectedAttachmentId: string | null;
  onClose: () => void;
  onSelectAttachment: (attachmentId: string) => void;
  loadPreview: (reportId: string, attachmentId: string) => Promise<Blob>;
  onDownload: (report: ManagedReportDetail, attachment: ManagedReportAttachment) => Promise<void>;
  labels: {
    preview: string;
    loading: string;
    download: string;
    noPreview: string;
    close: string;
    pdf: string;
    html: string;
  };
};

type PreviewState =
  | { kind: "idle" }
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "blob"; url: string; contentType: string };

function previewLabel(
  attachment: ManagedReportAttachment,
  labels: ManagedReportPreviewModalProps["labels"],
) {
  return attachment.previewKind === "html" ? labels.html : labels.pdf;
}

export function ManagedReportPreviewModal({
  open,
  report,
  selectedAttachmentId,
  onClose,
  onSelectAttachment,
  loadPreview,
  onDownload,
  labels,
}: ManagedReportPreviewModalProps) {
  const previewableAttachments = useMemo(
    () => (report?.attachments ?? []).filter((attachment) => attachment.canPreview),
    [report],
  );
  const selectedAttachment =
    previewableAttachments.find((attachment) => attachment.id === selectedAttachmentId) ?? null;

  const [previewState, setPreviewState] = useState<PreviewState>({ kind: "idle" });

  useEffect(() => {
    if (!open || !report || previewableAttachments.length === 0) {
      return;
    }

    if (!selectedAttachmentId || !previewableAttachments.some((item) => item.id === selectedAttachmentId)) {
      onSelectAttachment(previewableAttachments[0].id);
    }
  }, [onSelectAttachment, open, previewableAttachments, report, selectedAttachmentId]);

  useEffect(() => {
    if (!open || !report || !selectedAttachment) {
      return;
    }

    let isCancelled = false;
    let objectUrl: string | null = null;

    setPreviewState({ kind: "loading" });

    loadPreview(report.id, selectedAttachment.id)
      .then((blob) => {
        if (isCancelled) return;
        objectUrl = URL.createObjectURL(blob);
        setPreviewState({
          kind: "blob",
          url: objectUrl,
          contentType: blob.type,
        });
      })
      .catch((error: unknown) => {
        if (isCancelled) return;
        setPreviewState({
          kind: "error",
          message: error instanceof Error ? error.message : labels.noPreview,
        });
      });

    return () => {
      isCancelled = true;
      if (objectUrl) {
        URL.revokeObjectURL(objectUrl);
      }
    };
  }, [labels.noPreview, loadPreview, open, report, selectedAttachment]);

  if (!open || !report || !selectedAttachment) {
    return null;
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4"
      onClick={onClose}
    >
      <div
        className="mg-card flex h-[85vh] w-full max-w-6xl flex-col overflow-hidden"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="flex items-start justify-between gap-4 border-b border-[var(--mg-border)] px-5 py-4">
          <div className="min-w-0">
            <p className="text-xs uppercase tracking-[0.18em] text-[var(--mg-text-muted)]">
              {labels.preview}
            </p>
            <h3 className="truncate text-lg font-semibold text-[var(--mg-text-primary)]">
              {report.title}
            </h3>
            <p className="mt-1 truncate text-sm text-[var(--mg-text-secondary)]">
              {selectedAttachment.fileName}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-md border border-[var(--mg-border)] p-2 text-[var(--mg-text-secondary)] transition hover:text-[var(--mg-text-primary)]"
            aria-label={labels.close}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[var(--mg-border)] px-5 py-3">
          <div className="flex flex-wrap gap-2">
            {previewableAttachments.map((attachment) => (
              <button
                key={attachment.id}
                type="button"
                onClick={() => onSelectAttachment(attachment.id)}
                className={`rounded-full border px-3 py-1.5 text-sm transition ${
                  selectedAttachment.id === attachment.id
                    ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/12 text-[var(--mg-text-primary)]"
                    : "border-[var(--mg-border)] text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                }`}
              >
                {previewLabel(attachment, labels)}
              </button>
            ))}
          </div>

          <button
            type="button"
            onClick={() => onDownload(report, selectedAttachment)}
            className="mg-btn-secondary inline-flex items-center gap-2 px-3 py-2 text-sm"
          >
            <Download className="h-4 w-4" />
            {labels.download}
          </button>
        </div>

        <div className="min-h-0 flex-1 overflow-hidden bg-[var(--mg-bg-subtle)]">
          {previewState.kind === "loading" ? (
            <div className="flex h-full items-center justify-center gap-2 text-[var(--mg-text-secondary)]">
              <Loader2 className="h-5 w-5 animate-spin" />
              {labels.loading}
            </div>
          ) : null}

          {previewState.kind === "error" ? (
            <div className="flex h-full items-center justify-center px-6 text-center text-sm text-rose-400">
              {previewState.message}
            </div>
          ) : null}

          {previewState.kind === "blob" && selectedAttachment.previewKind === "html" ? (
            <iframe
              title={`${report.id}-${selectedAttachment.id}-html-preview`}
              src={previewState.url}
              sandbox=""
              className="h-full w-full border-0 bg-white"
            />
          ) : null}

          {previewState.kind === "blob" && selectedAttachment.previewKind === "pdf" ? (
            <iframe
              title={`${report.id}-${selectedAttachment.id}-pdf-preview`}
              src={previewState.url}
              className="h-full w-full border-0 bg-[var(--mg-bg)]"
            />
          ) : null}

          {previewState.kind === "idle" ? (
            <div className="flex h-full items-center justify-center gap-2 text-[var(--mg-text-secondary)]">
              <FileText className="h-5 w-5" />
              {labels.noPreview}
            </div>
          ) : null}
        </div>
      </div>
    </div>
  );
}
