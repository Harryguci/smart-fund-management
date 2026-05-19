"use client";

import { useEffect, useMemo, useState } from "react";
import { Download, FileText, Loader2 } from "lucide-react";
import type {
  ManagedReportAttachment,
  ManagedReportDetail,
} from "@/lib/api/managed-reports-types";

export type ManagedReportPreviewLabels = {
  preview: string;
  loading: string;
  download: string;
  noPreview: string;
  pdf: string;
  html: string;
};

type ManagedReportPreviewPanelProps = {
  report: ManagedReportDetail;
  selectedAttachmentId: string | null;
  onSelectAttachment: (attachmentId: string) => void;
  loadPreview: (reportId: string, attachmentId: string) => Promise<Blob>;
  onDownload: (report: ManagedReportDetail, attachment: ManagedReportAttachment) => Promise<void>;
  labels: ManagedReportPreviewLabels;
  inline?: boolean;
};

type PreviewState =
  | { kind: "idle" }
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "blob"; url: string; contentType: string };

function previewLabel(attachment: ManagedReportAttachment, labels: ManagedReportPreviewLabels) {
  return attachment.previewKind === "html" ? labels.html : labels.pdf;
}

export function ManagedReportPreviewPanel({
  report,
  selectedAttachmentId,
  onSelectAttachment,
  loadPreview,
  onDownload,
  labels,
  inline = false,
}: ManagedReportPreviewPanelProps) {
  const previewableAttachments = useMemo(
    () => report.attachments.filter((attachment) => attachment.canPreview),
    [report.attachments],
  );
  const selectedAttachment =
    previewableAttachments.find((attachment) => attachment.id === selectedAttachmentId) ?? null;

  const [previewState, setPreviewState] = useState<PreviewState>({ kind: "idle" });

  useEffect(() => {
    if (previewableAttachments.length === 0) {
      return;
    }

    if (!selectedAttachmentId || !previewableAttachments.some((item) => item.id === selectedAttachmentId)) {
      onSelectAttachment(previewableAttachments[0].id);
    }
  }, [onSelectAttachment, previewableAttachments, selectedAttachmentId]);

  useEffect(() => {
    if (!selectedAttachment) {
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
  }, [labels.noPreview, loadPreview, report.id, selectedAttachment]);

  if (previewableAttachments.length === 0 || !selectedAttachment) {
    return null;
  }

  const previewAreaClass = inline ? "min-h-[70vh]" : "min-h-0 flex-1";
  const iframeClass = inline ? "min-h-[70vh] w-full border-0" : "h-full w-full border-0";

  return (
    <section
      className={inline ? "mg-card flex flex-col overflow-hidden" : "flex h-full flex-col overflow-hidden"}
    >
      <header
        className={`flex flex-wrap items-center justify-between gap-3 border-b border-[var(--mg-border)] px-5 py-3 ${
          inline ? "" : "border-t"
        }`}
      >
        <div className="flex min-w-0 flex-col gap-1">
          {inline ? (
            <p className="text-xs uppercase tracking-[0.18em] text-[var(--mg-text-muted)]">
              {labels.preview}
            </p>
          ) : null}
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
          <p className="truncate text-sm text-[var(--mg-text-secondary)]">{selectedAttachment.fileName}</p>
        </div>

        <button
          type="button"
          onClick={() => onDownload(report, selectedAttachment)}
          className="mg-btn-secondary inline-flex shrink-0 items-center gap-2 px-3 py-2 text-sm"
        >
          <Download className="h-4 w-4" />
          {labels.download}
        </button>
      </header>

      <div className={`${previewAreaClass} overflow-hidden bg-[var(--mg-bg-subtle)]`}>
        {previewState.kind === "loading" ? (
          <div className="flex h-full min-h-[24rem] items-center justify-center gap-2 text-[var(--mg-text-secondary)]">
            <Loader2 className="h-5 w-5 animate-spin" />
            {labels.loading}
          </div>
        ) : null}

        {previewState.kind === "error" ? (
          <div className="flex h-full min-h-[24rem] items-center justify-center px-6 text-center text-sm text-rose-400">
            {previewState.message}
          </div>
        ) : null}

        {previewState.kind === "blob" && selectedAttachment.previewKind === "html" ? (
          <iframe
            title={`${report.id}-${selectedAttachment.id}-html-preview`}
            src={previewState.url}
            sandbox=""
            className={`${iframeClass} bg-white`}
          />
        ) : null}

        {previewState.kind === "blob" && selectedAttachment.previewKind === "pdf" ? (
          <iframe
            title={`${report.id}-${selectedAttachment.id}-pdf-preview`}
            src={previewState.url}
            className={`${iframeClass} bg-[var(--mg-bg)]`}
          />
        ) : null}

        {previewState.kind === "idle" ? (
          <div className="flex h-full min-h-[24rem] items-center justify-center gap-2 text-[var(--mg-text-secondary)]">
            <FileText className="h-5 w-5" />
            {labels.noPreview}
          </div>
        ) : null}
      </div>
    </section>
  );
}
