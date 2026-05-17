"use client";

import Link from "next/link";
import type { Route } from "next";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { Download, Eye, FileText, Loader2 } from "lucide-react";
import { NavReportPreviewModal } from "@/components/reports/nav-report-preview-modal";
import {
  downloadInvestorNavReport,
  getInvestorNavReportDetail,
  getInvestorNavReports,
  viewInvestorNavReport,
} from "@/lib/api/investor-balances";
import type { NavReportArtifactFormat, NavReportSummary } from "@/lib/api/nav-reports-types";
import { downloadBlob, reportFilename } from "@/lib/export-utils";

function toDisplayDate(value?: string | null) {
  if (!value) {
    return "N/A";
  }

  return new Date(value).toLocaleDateString("en-GB", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
}

export default function CertificateReportsPage() {
  const t = useTranslations("CertificateReports");
  const { data: session } = useSession();
  const accessToken = session?.accessToken;
  const [previewReportId, setPreviewReportId] = useState<string | null>(null);

  const reportsQuery = useQuery({
    queryKey: ["investorNavReports", accessToken],
    queryFn: () => getInvestorNavReports(accessToken!),
    enabled: !!accessToken,
  });

  const detailQuery = useQuery({
    queryKey: ["investorNavReportDetail", previewReportId, accessToken],
    queryFn: () => getInvestorNavReportDetail(accessToken!, previewReportId!),
    enabled: !!accessToken && !!previewReportId,
  });

  async function handleDownload(
    report: NavReportSummary,
    format: NavReportArtifactFormat,
  ) {
    if (!accessToken) {
      return;
    }

    const blob = await downloadInvestorNavReport(accessToken, report.id, format);
    await downloadBlob(
      blob,
      reportFilename("Investor_NAV_Report", report.fundId, format, report.valuationDate),
    );
  }

  const items = reportsQuery.data?.items ?? [];

  return (
    <section className="space-y-6">
      <div className="flex items-start justify-between gap-4">
        <div>
          <Link
            href={"/certificates" as Route}
            className="text-xs uppercase tracking-[0.16em] text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
          >
            {t("back")}
          </Link>
          <h1 className="mt-2 text-2xl font-semibold text-[var(--mg-text-primary)]">
            {t("title")}
          </h1>
          <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
            {t("subtitle")}
          </p>
        </div>
      </div>

      <div className="mg-card p-4">
        {reportsQuery.isLoading ? (
          <div className="flex items-center gap-2 py-8 text-[var(--mg-text-secondary)]">
            <Loader2 className="h-5 w-5 animate-spin" />
            {t("loading")}
          </div>
        ) : items.length === 0 ? (
          <div className="py-10 text-center text-[var(--mg-text-secondary)]">
            <FileText className="mx-auto h-8 w-8 text-[var(--mg-text-muted)]" />
            <p className="mt-3">{t("empty")}</p>
          </div>
        ) : (
          <div className="grid gap-4 md:grid-cols-2">
            {items.map((report) => (
              <article
                key={report.id}
                className="rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-5"
              >
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <p className="text-xs uppercase tracking-[0.18em] text-[var(--mg-text-muted)]">
                      {report.fundId}
                    </p>
                    <h2 className="mt-2 text-lg font-semibold text-[var(--mg-text-primary)]">
                      {report.title || report.fundName}
                    </h2>
                    <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
                      {report.fundName}
                    </p>
                  </div>
                  <span className="rounded-full border border-[var(--mg-border)] px-3 py-1 text-xs text-[var(--mg-text-secondary)]">
                    {toDisplayDate(report.valuationDate)}
                  </span>
                </div>

                <div className="mt-4 flex flex-wrap gap-2">
                  {report.availableFormats.map((format) => (
                    <span
                      key={`${report.id}-${format}`}
                      className="rounded-full border border-[var(--mg-border)] px-2.5 py-1 text-xs uppercase tracking-[0.12em] text-[var(--mg-text-secondary)]"
                    >
                      {format}
                    </span>
                  ))}
                </div>

                <div className="mt-5 flex flex-wrap gap-2">
                  <button
                    type="button"
                    onClick={() => setPreviewReportId(report.id)}
                    className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2 text-sm"
                  >
                    <Eye className="h-4 w-4" />
                    {t("preview")}
                  </button>
                  {report.availableFormats.map((format) => (
                    <button
                      key={`${report.id}-download-${format}`}
                      type="button"
                      onClick={() => handleDownload(report, format)}
                      className="mg-btn-secondary inline-flex items-center gap-2 px-3 py-2 text-sm"
                    >
                      <Download className="h-4 w-4" />
                      {format.toUpperCase()}
                    </button>
                  ))}
                </div>
              </article>
            ))}
          </div>
        )}
      </div>

      <NavReportPreviewModal
        open={!!previewReportId}
        report={detailQuery.data ?? null}
        onClose={() => setPreviewReportId(null)}
        loadPreview={(reportId, format) => viewInvestorNavReport(accessToken!, reportId, format)}
        onDownload={handleDownload}
        labels={{
          preview: t("preview"),
          loading: t("loadingPreview"),
          download: t("download"),
          noPreview: t("noPreview"),
          spreadsheet: t("spreadsheet"),
          pdf: t("pdf"),
          html: t("html"),
          close: t("close"),
        }}
      />
    </section>
  );
}
