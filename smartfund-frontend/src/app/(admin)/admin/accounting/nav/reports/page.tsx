"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import dynamic from "next/dynamic";
import { useTranslations } from "next-intl";
import { CheckCircle2, Download, Eye, Loader2, Plus, Send, Clock } from "lucide-react";
import { useSession } from "next-auth/react";
import { NavReportPreviewModal } from "@/components/reports/nav-report-preview-modal";
import {
  createNavReport,
  downloadNavReport,
  getNavReportDetail,
  getNavReportsList,
  publishNavReport,
  viewNavReport,
} from "@/lib/api/admin/funds";
import type { NavReportArtifactFormat, NavReportSummary } from "@/lib/api/nav-reports-types";
import { downloadBlob, reportFilename } from "@/lib/export-utils";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";

const PageHeader = dynamic(
  () => import("@/components/layout/page-header").then((m) => m.PageHeader),
  { ssr: false },
);

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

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

export default function NavReportsPage() {
  const t = useTranslations("NavReports");
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  const [showCreateModal, setShowCreateModal] = useState(false);
  const [selectedFundId, setSelectedFundId] = useState("");
  const [selectedFromDate, setSelectedFromDate] = useState("");
  const [selectedToDate, setSelectedToDate] = useState("");
  const [filterFundId, setFilterFundId] = useState("");
  const [filterStatus, setFilterStatus] = useState("");
  const [previewReportId, setPreviewReportId] = useState<string | null>(null);

  const accessToken = session?.accessToken;

  const adminFundsQuery = useFundsSummary();
  const funds = (adminFundsQuery.data ?? []).map((fund) => ({
    id: fund.fundId,
    code: fund.fundId,
    name: fund.name,
  }));

  const reportsQuery = useQuery({
    queryKey: ["navReports", filterFundId, filterStatus, accessToken],
    queryFn: () =>
      getNavReportsList(
        accessToken!,
        filterFundId || undefined,
        filterStatus || undefined,
      ),
    enabled: !!accessToken,
  });

  const previewDetailQuery = useQuery({
    queryKey: ["navReportDetail", previewReportId, accessToken],
    queryFn: () => getNavReportDetail(previewReportId!, accessToken!),
    enabled: !!accessToken && !!previewReportId,
  });

  const createMutation = useMutation({
    mutationFn: () =>
      createNavReport(
        selectedFundId,
        accessToken!,
        selectedFromDate || undefined,
        selectedToDate || undefined,
      ),
    onSuccess: async () => {
      setShowCreateModal(false);
      setSelectedFundId("");
      setSelectedFromDate("");
      setSelectedToDate("");
      await queryClient.invalidateQueries({ queryKey: ["navReports"] });
    },
  });

  const publishMutation = useMutation({
    mutationFn: (reportId: string) => publishNavReport(reportId, accessToken!),
    onSuccess: async (_, reportId) => {
      await queryClient.invalidateQueries({ queryKey: ["navReports"] });
      await queryClient.invalidateQueries({ queryKey: ["navReportDetail", reportId] });
    },
  });

  async function handleDownload(
    report: NavReportSummary,
    format: NavReportArtifactFormat,
  ) {
    if (!accessToken) {
      return;
    }

    const blob = await downloadNavReport(report.id, format, accessToken);
    await downloadBlob(
      blob,
      reportFilename("NAV_Report", report.fundId, format, report.valuationDate),
    );
  }

  const items = reportsQuery.data?.items ?? [];

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />

      <div className="mg-card flex flex-wrap items-center justify-between gap-3 p-4">
        <div className="flex flex-wrap items-center gap-3">
          <select
            className={`${inputClassName} w-52`}
            value={filterFundId}
            onChange={(event) => setFilterFundId(event.target.value)}
          >
            <option value="">{t("allFunds")}</option>
            {funds.map((fund) => (
              <option key={fund.code} value={fund.code}>
                {fund.code}
              </option>
            ))}
          </select>
          <select
            className={`${inputClassName} w-44`}
            value={filterStatus}
            onChange={(event) => setFilterStatus(event.target.value)}
          >
            <option value="">{t("allStatuses")}</option>
            <option value="Draft">{t("draft")}</option>
            <option value="Published">{t("published")}</option>
          </select>
        </div>
        <button
          type="button"
          onClick={() => setShowCreateModal(true)}
          className="mg-btn-primary inline-flex items-center gap-2"
        >
          <Plus className="h-4 w-4" />
          {t("createReport")}
        </button>
      </div>

      <div className="mg-card p-4">
        {reportsQuery.isLoading ? (
          <div className="flex items-center gap-2 py-6 text-[var(--mg-text-secondary)]">
            <Loader2 className="h-5 w-5 animate-spin" />
            {t("loading")}
          </div>
        ) : items.length === 0 ? (
          <p className="py-6 text-center text-[var(--mg-text-secondary)]">
            {t("noReports")}
          </p>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border)] text-sm">
              <thead>
                <tr className="text-left font-semibold text-[var(--mg-text-secondary)]">
                  <th className="px-3 py-2">{t("fund")}</th>
                  <th className="px-3 py-2">{t("valuationDate")}</th>
                  <th className="px-3 py-2">{t("formats")}</th>
                  <th className="px-3 py-2">{t("status")}</th>
                  <th className="px-3 py-2">{t("created")}</th>
                  <th className="px-3 py-2">{t("actions")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border)]">
                {items.map((report) => (
                  <tr key={report.id} className="hover:bg-[var(--mg-border-ghost)]/40">
                    <td className="px-3 py-3">
                      <div className="font-medium text-[var(--mg-text-primary)]">
                        {report.fundId}
                      </div>
                      <div className="text-xs text-[var(--mg-text-secondary)]">
                        {report.fundName}
                      </div>
                    </td>
                    <td className="px-3 py-3 text-[var(--mg-text-primary)]">
                      {toDisplayDate(report.valuationDate)}
                    </td>
                    <td className="px-3 py-3">
                      <div className="flex flex-wrap gap-2">
                        {report.availableFormats.map((format) => (
                          <span
                            key={`${report.id}-${format}`}
                            className="rounded-full border border-[var(--mg-border)] px-2.5 py-1 text-xs uppercase tracking-[0.12em] text-[var(--mg-text-secondary)]"
                          >
                            {format}
                          </span>
                        ))}
                      </div>
                    </td>
                    <td className="px-3 py-3">
                      {report.status === "Published" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-500/15 px-2 py-0.5 text-xs font-medium text-emerald-800 dark:text-green-300">
                          <CheckCircle2 className="h-3 w-3" />
                          {t("published")}
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-500/15 px-2 py-0.5 text-xs font-medium text-amber-800 dark:text-yellow-300">
                          <Clock className="h-3 w-3" />
                          {t("draft")}
                        </span>
                      )}
                    </td>
                    <td className="px-3 py-3 text-[var(--mg-text-muted)]">
                      {toDisplayDate(report.createdAtUtc)}
                    </td>
                    <td className="px-3 py-3">
                      <div className="flex flex-wrap gap-2">
                        <button
                          type="button"
                          onClick={() => setPreviewReportId(report.id)}
                          className="mg-btn-secondary inline-flex items-center gap-1 px-3 py-1.5 text-xs"
                        >
                          <Eye className="h-3.5 w-3.5" />
                          {t("preview")}
                        </button>
                        {report.availableFormats.map((format) => (
                          <button
                            key={`${report.id}-download-${format}`}
                            type="button"
                            onClick={() => handleDownload(report, format)}
                            className="mg-btn-secondary inline-flex items-center gap-1 px-2.5 py-1.5 text-xs"
                          >
                            <Download className="h-3.5 w-3.5" />
                            {format.toUpperCase()}
                          </button>
                        ))}
                        {report.status === "Draft" ? (
                          <button
                            type="button"
                            onClick={() => publishMutation.mutate(report.id)}
                            disabled={publishMutation.isPending}
                            className="mg-btn-primary inline-flex items-center gap-1 px-3 py-1.5 text-xs"
                          >
                            {publishMutation.isPending ? (
                              <Loader2 className="h-3.5 w-3.5 animate-spin" />
                            ) : (
                              <Send className="h-3.5 w-3.5" />
                            )}
                            {t("publish")}
                          </button>
                        ) : null}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {showCreateModal ? (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4"
          onClick={() => setShowCreateModal(false)}
        >
          <div
            className="mg-card w-full max-w-lg p-6"
            onClick={(event) => event.stopPropagation()}
          >
            <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">
              {t("createReport")}
            </h3>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
              {t("createHelp")}
            </p>
            <div className="mt-5 space-y-3">
              <div>
                <label className="mb-1 block text-sm font-medium">{t("fund")}</label>
                <select
                  className={inputClassName}
                  value={selectedFundId}
                  onChange={(event) => setSelectedFundId(event.target.value)}
                >
                  <option value="">{t("selectFund")}</option>
                  {funds.map((fund) => (
                    <option key={fund.code} value={fund.code}>
                      {fund.code} - {fund.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                  <label className="mb-1 block text-sm font-medium">{t("fromDate")}</label>
                  <input
                    type="date"
                    className={inputClassName}
                    value={selectedFromDate}
                    onChange={(event) => setSelectedFromDate(event.target.value)}
                  />
                </div>
                <div>
                  <label className="mb-1 block text-sm font-medium">{t("toDate")}</label>
                  <input
                    type="date"
                    className={inputClassName}
                    value={selectedToDate}
                    onChange={(event) => setSelectedToDate(event.target.value)}
                  />
                </div>
              </div>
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
                disabled={!selectedFundId || createMutation.isPending}
                className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2"
              >
                {createMutation.isPending ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : null}
                {createMutation.isPending ? t("creating") : t("createDraft")}
              </button>
            </div>
          </div>
        </div>
      ) : null}

      <NavReportPreviewModal
        open={!!previewReportId}
        report={previewDetailQuery.data ?? null}
        onClose={() => setPreviewReportId(null)}
        loadPreview={(reportId, format) => viewNavReport(reportId, format, accessToken!)}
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
    </div>
  );
}
