"use client";

import { useEffect, useMemo, useState } from "react";
import { Download, FileSpreadsheet, FileText, Loader2, X } from "lucide-react";
import type {
  NavReportArtifactFormat,
  NavReportDetail,
  NavReportPreviewResponse,
  NavReportSpreadsheetPreview,
} from "@/lib/api/nav-reports-types";

type NavReportPreviewModalProps = {
  open: boolean;
  report: NavReportDetail | null;
  onClose: () => void;
  loadPreview: (
    reportId: string,
    format: NavReportArtifactFormat,
  ) => Promise<NavReportPreviewResponse>;
  onDownload: (report: NavReportDetail, format: NavReportArtifactFormat) => Promise<void>;
  labels: {
    preview: string;
    loading: string;
    download: string;
    noPreview: string;
    spreadsheet: string;
    pdf: string;
    html: string;
    close: string;
  };
};

type PreviewState =
  | { kind: "idle" }
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "blob"; url: string; contentType: string }
  | { kind: "spreadsheet"; data: NavReportSpreadsheetPreview };

function formatLabel(format: NavReportArtifactFormat, labels: NavReportPreviewModalProps["labels"]) {
  switch (format) {
    case "pdf":
      return labels.pdf;
    case "html":
      return labels.html;
    case "xlsx":
      return labels.spreadsheet;
  }
}

export function NavReportPreviewModal({
  open,
  report,
  onClose,
  loadPreview,
  onDownload,
  labels,
}: NavReportPreviewModalProps) {
  const availableFormats = useMemo(
    () => report?.availableFormats ?? [],
    [report],
  );
  const [selectedFormat, setSelectedFormat] = useState<NavReportArtifactFormat | null>(null);
  const [previewState, setPreviewState] = useState<PreviewState>({ kind: "idle" });

  useEffect(() => {
    if (!open || !report) {
      setSelectedFormat(null);
      return;
    }

    setSelectedFormat(report.availableFormats[0] ?? null);
  }, [open, report]);

  useEffect(() => {
    if (!open || !report || !selectedFormat) {
      return;
    }

    let isCancelled = false;
    let objectUrl: string | null = null;

    setPreviewState({ kind: "loading" });

    loadPreview(report.id, selectedFormat)
      .then((result) => {
        if (isCancelled) {
          return;
        }

        if (result.kind === "spreadsheet") {
          setPreviewState({ kind: "spreadsheet", data: result.preview });
          return;
        }

        objectUrl = URL.createObjectURL(result.blob);
        setPreviewState({
          kind: "blob",
          url: objectUrl,
          contentType: result.blob.type,
        });
      })
      .catch((error: unknown) => {
        if (isCancelled) {
          return;
        }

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
  }, [labels.noPreview, loadPreview, open, report, selectedFormat]);

  if (!open || !report) {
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
              {report.title || `${report.fundId} NAV report`}
            </h3>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
              {report.fundId} · {report.fundName}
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
            {availableFormats.map((format) => (
              <button
                key={format}
                type="button"
                onClick={() => setSelectedFormat(format)}
                className={`rounded-full border px-3 py-1.5 text-sm transition ${
                  selectedFormat === format
                    ? "border-[var(--mg-accent-start)] bg-[var(--mg-accent-start)]/12 text-[var(--mg-text-primary)]"
                    : "border-[var(--mg-border)] text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)]"
                }`}
              >
                {formatLabel(format, labels)}
              </button>
            ))}
          </div>
          {selectedFormat ? (
            <button
              type="button"
              onClick={() => onDownload(report, selectedFormat)}
              className="mg-btn-secondary inline-flex items-center gap-2 px-3 py-2 text-sm"
            >
              <Download className="h-4 w-4" />
              {labels.download}
            </button>
          ) : null}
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

          {previewState.kind === "blob" && selectedFormat === "html" ? (
            <iframe
              title={`${report.id}-html-preview`}
              src={previewState.url}
              className="h-full w-full border-0 bg-white"
            />
          ) : null}

          {previewState.kind === "blob" && selectedFormat === "pdf" ? (
            <iframe
              title={`${report.id}-pdf-preview`}
              src={previewState.url}
              className="h-full w-full border-0 bg-[var(--mg-bg)]"
            />
          ) : null}

          {previewState.kind === "spreadsheet" ? (
            <div className="flex h-full flex-col overflow-hidden">
              <div className="flex items-center gap-2 border-b border-[var(--mg-border)] px-5 py-3 text-sm text-[var(--mg-text-secondary)]">
                <FileSpreadsheet className="h-4 w-4" />
                {previewState.data.sheetName}
              </div>
              <div className="min-h-0 flex-1 overflow-auto">
                <table className="min-w-full divide-y divide-[var(--mg-border)] text-sm">
                  <thead className="sticky top-0 bg-[var(--mg-bg)]">
                    <tr>
                      {previewState.data.columns.map((column) => (
                        <th
                          key={column}
                          className="whitespace-nowrap px-4 py-3 text-left font-medium text-[var(--mg-text-secondary)]"
                        >
                          {column}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[var(--mg-border)]">
                    {previewState.data.rows.map((row, rowIndex) => (
                      <tr key={`${report.id}-row-${rowIndex}`}>
                        {row.map((cell, cellIndex) => (
                          <td
                            key={`${report.id}-cell-${rowIndex}-${cellIndex}`}
                            className="whitespace-nowrap px-4 py-3 text-[var(--mg-text-primary)]"
                          >
                            {cell}
                          </td>
                        ))}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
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
