"use client";

import { useState } from "react";
import dynamic from "next/dynamic";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { Download, Eye, FileText, Loader2, Plus, X } from "lucide-react";
import { ManagedReportPreviewModal } from "@/components/reports/managed-report-preview-modal";
import {
  createManagedReport,
  downloadManagedReportAttachment,
  getManagedReportDetail,
  getManagedReportsList,
  previewManagedReportAttachment,
} from "@/lib/api/admin/report-library";
import type {
  ManagedReportAttachment,
  ManagedReportDetail,
} from "@/lib/api/managed-reports-types";
import { downloadBlob } from "@/lib/export-utils";

const PageHeader = dynamic(
  () => import("@/components/layout/page-header").then((m) => m.PageHeader),
  { ssr: false },
);

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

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

export default function ManagedReportsAdminPage() {
  const t = useTranslations("ManagedReportsAdmin");
  const { data: session } = useSession();
  const queryClient = useQueryClient();
  const accessToken = session?.accessToken;

  const [showCreateModal, setShowCreateModal] = useState(false);
  const [selectedReportId, setSelectedReportId] = useState<string | null>(null);
  const [selectedAttachmentId, setSelectedAttachmentId] = useState<string | null>(null);
  const [title, setTitle] = useState("");
  const [summary, setSummary] = useState("");
  const [files, setFiles] = useState<File[]>([]);

  const reportsQuery = useQuery({
    queryKey: ["managedReportsAdmin", accessToken],
    queryFn: () => getManagedReportsList(accessToken!),
    enabled: !!accessToken,
  });

  const detailQuery = useQuery({
    queryKey: ["managedReportAdminDetail", selectedReportId, accessToken],
    queryFn: () => getManagedReportDetail(accessToken!, selectedReportId!),
    enabled: !!accessToken && !!selectedReportId,
  });

  const createMutation = useMutation({
    mutationFn: () => createManagedReport(accessToken!, { title, summary, files }),
    onSuccess: async (report) => {
      setShowCreateModal(false);
      setTitle("");
      setSummary("");
      setFiles([]);
      setSelectedReportId(report.id);
      await queryClient.invalidateQueries({ queryKey: ["managedReportsAdmin"] });
    },
  });

  async function handleDownload(report: ManagedReportDetail, attachment: ManagedReportAttachment) {
    if (!accessToken) return;
    const blob = await downloadManagedReportAttachment(accessToken, report.id, attachment.id);
    await downloadBlob(blob, attachment.fileName);
  }

  const selectedReport = detailQuery.data ?? null;
  const items = reportsQuery.data?.items ?? [];

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />

      <div className="mg-card flex items-center justify-between gap-3 p-4">
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("uploadHelp")}</p>
        <button
          type="button"
          onClick={() => setShowCreateModal(true)}
          className="mg-btn-primary inline-flex items-center gap-2"
        >
          <Plus className="h-4 w-4" />
          {t("createReport")}
        </button>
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

              <div className="flex flex-wrap gap-2">
                <button
                  type="button"
                  onClick={() => setSelectedReportId(report.id)}
                  className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2 text-sm"
                >
                  <Eye className="h-4 w-4" />
                  {t("viewDetails")}
                </button>
              </div>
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

      {showCreateModal ? (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4"
          onClick={() => setShowCreateModal(false)}
        >
          <div
            className="mg-card w-full max-w-xl p-6"
            onClick={(event) => event.stopPropagation()}
          >
            <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">{t("createReport")}</h3>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("createHelp")}</p>

            <div className="mt-5 space-y-4">
              <div>
                <label className="mb-1 block text-sm font-medium">{t("reportTitle")}</label>
                <input
                  className={inputClassName}
                  value={title}
                  onChange={(event) => setTitle(event.target.value)}
                  placeholder={t("titlePlaceholder")}
                />
              </div>
              <div>
                <label className="mb-1 block text-sm font-medium">{t("summary")}</label>
                <textarea
                  className={`${inputClassName} min-h-28`}
                  value={summary}
                  onChange={(event) => setSummary(event.target.value)}
                  placeholder={t("summaryPlaceholder")}
                />
              </div>
              <div>
                <label className="mb-1 block text-sm font-medium">{t("attachmentsLabel")}</label>
                <input
                  type="file"
                  accept=".pdf,.docx,.xlsx,.html"
                  multiple
                  onChange={(event) => setFiles(Array.from(event.target.files ?? []))}
                  className={inputClassName}
                />
                <p className="mt-2 text-xs text-[var(--mg-text-secondary)]">{t("allowedFormats")}</p>
                {files.length > 0 ? (
                  <ul className="mt-3 space-y-1 text-sm text-[var(--mg-text-secondary)]">
                    {files.map((file) => (
                      <li key={`${file.name}-${file.lastModified}`}>{file.name}</li>
                    ))}
                  </ul>
                ) : null}
              </div>
              {createMutation.isError ? (
                <p className="text-sm text-rose-400">
                  {createMutation.error instanceof Error ? createMutation.error.message : t("createFailed")}
                </p>
              ) : null}
            </div>

            <div className="mt-6 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setShowCreateModal(false)}
                className="mg-btn-secondary px-4 py-2"
              >
                {t("cancel")}
              </button>
              <button
                type="button"
                onClick={() => createMutation.mutate()}
                disabled={!title.trim() || files.length === 0 || createMutation.isPending}
                className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2"
              >
                {createMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : null}
                {createMutation.isPending ? t("creating") : t("createNow")}
              </button>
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
          previewManagedReportAttachment(accessToken!, reportId, attachmentId)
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
    </div>
  );
}
