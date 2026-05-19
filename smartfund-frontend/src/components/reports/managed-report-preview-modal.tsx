"use client";

import { X } from "lucide-react";
import type {
  ManagedReportAttachment,
  ManagedReportDetail,
} from "@/lib/api/managed-reports-types";
import {
  ManagedReportPreviewPanel,
  type ManagedReportPreviewLabels,
} from "@/components/reports/managed-report-preview-panel";

type ManagedReportPreviewModalProps = {
  open: boolean;
  report: ManagedReportDetail | null;
  selectedAttachmentId: string | null;
  onClose: () => void;
  onSelectAttachment: (attachmentId: string) => void;
  loadPreview: (reportId: string, attachmentId: string) => Promise<Blob>;
  onDownload: (report: ManagedReportDetail, attachment: ManagedReportAttachment) => Promise<void>;
  labels: ManagedReportPreviewLabels & { close: string };
};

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
  if (!open || !report) {
    return null;
  }

  const { close: closeLabel, ...panelLabels } = labels;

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
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-md border border-[var(--mg-border)] p-2 text-[var(--mg-text-secondary)] transition hover:text-[var(--mg-text-primary)]"
            aria-label={closeLabel}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <ManagedReportPreviewPanel
          report={report}
          selectedAttachmentId={selectedAttachmentId}
          onSelectAttachment={onSelectAttachment}
          loadPreview={loadPreview}
          onDownload={onDownload}
          labels={panelLabels}
        />
      </div>
    </div>
  );
}
