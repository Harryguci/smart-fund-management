"use client";

import type { Route } from "next";
import Link from "next/link";
import { useState } from "react";
import { useParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { ArrowLeft, Download, FileText, Loader2 } from "lucide-react";
import { ManagedReportPreviewPanel } from "@/components/reports/managed-report-preview-panel";
import {
  downloadInvestorReportAttachment,
  downloadInvestorReportBundle,
  getInvestorReportDetail,
  previewInvestorReportAttachment,
} from "@/lib/api/reports";
import type {
  ManagedReportAttachment,
  ManagedReportDetail,
} from "@/lib/api/managed-reports-types";
import { downloadBlob } from "@/lib/export-utils";
import { formatFileSize, packageFileName, toDisplayDate } from "../report-utils";

export default function InvestorReportDetailPage() {
  const t = useTranslations("ManagedReportsInvestor");
  const params = useParams<{ reportId: string }>();
  const { data: session } = useSession();
  const accessToken = session?.accessToken;
  const reportId = typeof params.reportId === "string" ? params.reportId : "";
  const [selectedAttachmentId, setSelectedAttachmentId] = useState<string | null>(null);

  const detailQuery = useQuery({
    queryKey: ["managedReportInvestorDetail", reportId, accessToken],
    queryFn: () => getInvestorReportDetail(accessToken!, reportId),
    enabled: !!accessToken && !!reportId,
  });

  async function handleDownload(report: ManagedReportDetail, attachment: ManagedReportAttachment) {
    if (!accessToken) return;
    const blob = await downloadInvestorReportAttachment(accessToken, report.id, attachment.id);
    await downloadBlob(blob, attachment.fileName);
  }

  async function handleBundleDownload(report: ManagedReportDetail) {
    if (!accessToken) return;
    const blob = await downloadInvestorReportBundle(accessToken, report.id);
    await downloadBlob(blob, packageFileName(report));
  }

  const report = detailQuery.data ?? null;
  const hasPreviewable = (report?.previewableAttachmentCount ?? 0) > 0;

  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <Link
          href={"/reports" as Route}
          className="inline-flex items-center gap-2 text-sm text-[var(--mg-text-secondary)] transition hover:text-[var(--mg-text-primary)]"
        >
          <ArrowLeft className="h-4 w-4" />
          {t("title")}
        </Link>
      </div>

      {detailQuery.isLoading ? (
        <div className="mg-card flex items-center gap-2 p-6 text-[var(--mg-text-secondary)]">
          <Loader2 className="h-5 w-5 animate-spin" />
          {t("loadingDetails")}
        </div>
      ) : report ? (
        <>
          <div className="mg-card space-y-4 p-6">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div className="min-w-0">
                <div className="flex flex-wrap gap-2">
                  <span className="rounded-full border border-[var(--mg-border)] px-2.5 py-1 text-xs text-[var(--mg-text-secondary)]">
                    {report.reportType}
                  </span>
                  <span className="rounded-full bg-emerald-500/15 px-2.5 py-1 text-xs text-emerald-700">
                    {t("published")}
                  </span>
                </div>
                <h1 className="mt-3 text-2xl font-semibold text-[var(--mg-text-primary)]">
                  {report.title}
                </h1>
                <p className="mt-2 max-w-3xl text-sm text-[var(--mg-text-secondary)]">
                  {report.summary || t("noSummary")}
                </p>
              </div>

              <button
                type="button"
                onClick={() => handleBundleDownload(report)}
                className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2 text-sm"
              >
                <Download className="h-4 w-4" />
                {t("downloadPackage")}
              </button>
            </div>

            <div className="flex flex-wrap gap-3 text-xs text-[var(--mg-text-muted)]">
              <span>
                {t("publishedAt", {
                  date: toDisplayDate(report.publishedAtUtc ?? report.createdAtUtc),
                })}
              </span>
              {hasPreviewable ? (
                <span>{t("previewable", { count: report.previewableAttachmentCount })}</span>
              ) : null}
              <span>
                {report.attachmentCount} {t("attachments")}
              </span>
            </div>
          </div>

          {hasPreviewable ? (
            <ManagedReportPreviewPanel
              inline
              report={report}
              selectedAttachmentId={selectedAttachmentId}
              onSelectAttachment={setSelectedAttachmentId}
              loadPreview={(currentReportId, attachmentId) =>
                previewInvestorReportAttachment(accessToken!, currentReportId, attachmentId)
              }
              onDownload={handleDownload}
              labels={{
                preview: t("preview"),
                loading: t("loadingPreview"),
                download: t("download"),
                noPreview: t("noPreview"),
                pdf: t("pdf"),
                html: t("html"),
              }}
            />
          ) : null}

          <div className="space-y-4">
            <h2 className="text-sm font-medium text-[var(--mg-text-secondary)]">{t("attachments")}</h2>
            {report.attachments.length === 0 ? (
              <div className="mg-card py-10 text-center text-[var(--mg-text-secondary)]">
                <FileText className="mx-auto h-8 w-8 text-[var(--mg-text-muted)]" />
                <p className="mt-3">{t("empty")}</p>
              </div>
            ) : (
              report.attachments.map((attachment) => {
                const isSelected = selectedAttachmentId === attachment.id;
                const isPreviewable = attachment.canPreview;

                return (
                  <div
                    key={attachment.id}
                    role={isPreviewable ? "button" : undefined}
                    tabIndex={isPreviewable ? 0 : undefined}
                    onClick={isPreviewable ? () => setSelectedAttachmentId(attachment.id) : undefined}
                    onKeyDown={
                      isPreviewable
                        ? (event) => {
                            if (event.key === "Enter" || event.key === " ") {
                              event.preventDefault();
                              setSelectedAttachmentId(attachment.id);
                            }
                          }
                        : undefined
                    }
                    className={`mg-card flex flex-wrap items-center justify-between gap-3 p-4 transition ${
                      isPreviewable ? "cursor-pointer hover:border-[var(--mg-accent-start)]/40" : ""
                    } ${isSelected && isPreviewable ? "border-[var(--mg-accent-start)]/60 ring-1 ring-[var(--mg-accent-start)]/20" : ""}`}
                  >
                    <div className="min-w-0">
                      <p className="truncate font-medium text-[var(--mg-text-primary)]">
                        {attachment.fileName}
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
                        {attachment.extension.replace(".", "").toUpperCase()} ·{" "}
                        {formatFileSize(attachment.fileSize)} · {toDisplayDate(attachment.createdAtUtc)}
                      </p>
                    </div>
                    <button
                      type="button"
                      onClick={(event) => {
                        event.stopPropagation();
                        handleDownload(report, attachment);
                      }}
                      className="mg-btn-primary inline-flex items-center gap-2 px-3 py-2 text-sm"
                    >
                      <Download className="h-4 w-4" />
                      {t("download")}
                    </button>
                  </div>
                );
              })
            )}
          </div>
        </>
      ) : (
        <div className="mg-card p-6">
          <p className="text-sm text-rose-400">{t("loadError")}</p>
        </div>
      )}
    </section>
  );
}
