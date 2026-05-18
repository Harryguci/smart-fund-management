"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { Download, Eye, FileText, Loader2, X } from "lucide-react";
import { ManagedReportPreviewModal } from "@/components/reports/managed-report-preview-modal";
import {
  downloadInvestorReportAttachment,
  getInvestorReportDetail,
  getInvestorReports,
  previewInvestorReportAttachment,
} from "@/lib/api/reports";
import type {
  ManagedReportAttachment,
  ManagedReportDetail,
} from "@/lib/api/managed-reports-types";
import { downloadBlob } from "@/lib/export-utils";

function toDisplayDate(value?: string | null) {
  if (!value) return "N/A";
  return new Date(value).toLocaleDateString("en-GB", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
}

function formatFileSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export default function InvestorReportsPage() {
  const t = useTranslations("ManagedReportsInvestor");
  const { data: session } = useSession();
  const accessToken = session?.accessToken;

  const [selectedReportId, setSelectedReportId] = useState<string | null>(null);
  const [selectedAttachmentId, setSelectedAttachmentId] = useState<string | null>(null);

  const reportsQuery = useQuery({
    queryKey: ["managedReportsInvestor", accessToken],
    queryFn: () => getInvestorReports(accessToken!),
    enabled: !!accessToken,
  });

  const detailQuery = useQuery({
    queryKey: ["managedReportInvestorDetail", selectedReportId, accessToken],
    queryFn: () => getInvestorReportDetail(accessToken!, selectedReportId!),
    enabled: !!accessToken && !!selectedReportId,
  });

  async function handleDownload(report: ManagedReportDetail, attachment: ManagedReportAttachment) {
    if (!accessToken) return;
    const blob = await downloadInvestorReportAttachment(accessToken, report.id, attachment.id);
    await downloadBlob(blob, attachment.fileName);
  }

  const items = reportsQuery.data?.items ?? [];
  const selectedReport = detailQuery.data ?? null;

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-[var(--mg-text-primary)]">{t("title")}</h1>
        <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <div className="grid gap-4 lg:grid-cols-2">
        {reportsQuery.isLoading ? (
          <div className="mg-card flex items-center gap-2 p-6 text-[var(--mg-text-secondary)] lg:col-span-2">
            <Loader2 className="h-5 w-5 animate-spin" />
            {t("loading")}
          </div>
        ) : items.length === 0 ? (
          <div className="mg-card py-10 text-center text-[var(--mg-text-secondary)] lg:col-span-2">
            <FileText className="mx-auto h-8 w-8 text-[var(--mg-text-muted)]" />
            <p className="mt-3">{t("empty")}</p>
          </div>
        ) : (
          items.map((report) => (
            <article key={report.id} className="mg-card space-y-4 p-5">
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <h2 className="truncate text-lg font-semibold text-[var(--mg-text-primary)]">
                    {report.title}
                  </h2>
                  <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
                    {report.summary || t("noSummary")}
                  </p>
                </div>
                <span className="rounded-full border border-[var(--mg-border)] px-3 py-1 text-xs text-[var(--mg-text-secondary)]">
                  {report.attachmentCount} {t("attachments")}
                </span>
              </div>

              <div className="flex flex-wrap gap-3 text-xs text-[var(--mg-text-muted)]">
                <span>{t("createdAt", { date: toDisplayDate(report.createdAtUtc) })}</span>
                <span>{t("previewable", { count: report.previewableAttachmentCount })}</span>
              </div>

              <button
                type="button"
                onClick={() => setSelectedReportId(report.id)}
                className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2 text-sm"
              >
                <Eye className="h-4 w-4" />
                {t("viewReport")}
              </button>
            </article>
          ))
        )}
      </div>

      {selectedReportId ? (
        <div
          className="fixed inset-0 z-40 flex items-center justify-center bg-[var(--mg-overlay)] p-4"
          onClick={() => setSelectedReportId(null)}
        >
          <div
            className="mg-card flex max-h-[85vh] w-full max-w-4xl flex-col overflow-hidden"
            onClick={(event) => event.stopPropagation()}
          >
            <div className="flex items-start justify-between gap-4 border-b border-[var(--mg-border)] px-5 py-4">
              <div className="min-w-0">
                <h3 className="truncate text-lg font-semibold text-[var(--mg-text-primary)]">
                  {selectedReport?.title ?? t("loading")}
                </h3>
                <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
                  {selectedReport?.summary || t("noSummary")}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setSelectedReportId(null)}
                className="rounded-md border border-[var(--mg-border)] p-2 text-[var(--mg-text-secondary)] transition hover:text-[var(--mg-text-primary)]"
                aria-label={t("close")}
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="min-h-0 flex-1 overflow-auto p-5">
              {detailQuery.isLoading ? (
                <div className="flex items-center gap-2 text-[var(--mg-text-secondary)]">
                  <Loader2 className="h-5 w-5 animate-spin" />
                  {t("loadingDetails")}
                </div>
              ) : selectedReport ? (
                <div className="space-y-3">
                  {selectedReport.attachments.map((attachment) => (
                    <div
                      key={attachment.id}
                      className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4"
                    >
                      <div className="min-w-0">
                        <p className="truncate font-medium text-[var(--mg-text-primary)]">
                          {attachment.fileName}
                        </p>
                        <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
                          {attachment.extension.replace(".", "").toUpperCase()} · {formatFileSize(attachment.fileSize)}
                        </p>
                      </div>
                      <div className="flex flex-wrap gap-2">
                        {attachment.canPreview ? (
                          <button
                            type="button"
                            onClick={() => setSelectedAttachmentId(attachment.id)}
                            className="mg-btn-secondary inline-flex items-center gap-2 px-3 py-2 text-sm"
                          >
                            <Eye className="h-4 w-4" />
                            {t("preview")}
                          </button>
                        ) : null}
                        <button
                          type="button"
                          onClick={() => handleDownload(selectedReport, attachment)}
                          className="mg-btn-primary inline-flex items-center gap-2 px-3 py-2 text-sm"
                        >
                          <Download className="h-4 w-4" />
                          {t("download")}
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              ) : (
                <p className="text-sm text-rose-400">{t("loadError")}</p>
              )}
            </div>
          </div>
        </div>
      ) : null}

      <ManagedReportPreviewModal
        open={!!selectedAttachmentId && !!selectedReport}
        report={selectedReport}
        selectedAttachmentId={selectedAttachmentId}
        onClose={() => setSelectedAttachmentId(null)}
        onSelectAttachment={(attachmentId) => setSelectedAttachmentId(attachmentId)}
        loadPreview={(reportId, attachmentId) =>
          previewInvestorReportAttachment(accessToken!, reportId, attachmentId)
        }
        onDownload={handleDownload}
        labels={{
          preview: t("preview"),
          loading: t("loadingPreview"),
          download: t("download"),
          noPreview: t("noPreview"),
          close: t("close"),
          pdf: t("pdf"),
          html: t("html"),
        }}
      />
    </section>
  );
}
