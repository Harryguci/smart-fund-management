"use client";

import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import dynamic from "next/dynamic";
import { useTranslations } from "next-intl";
import {
  Building2,
  Calendar,
  Download,
  FileText,
  Plus,
  Send,
  Loader2,
  CheckCircle2,
  Clock,
  Filter,
  Globe,
} from "lucide-react";
import { useSession } from "next-auth/react";
import {
  createNavReport,
  getNavReportsList,
  publishNavReport,
  downloadNavReport,
} from "@/lib/api/admin/funds";
import { getFunds } from "@/lib/api/accounting";
import { downloadBlob } from "@/lib/export-utils";

const PageHeader = dynamic(
  () => import("@/components/layout/page-header").then((m) => m.PageHeader),
  { ssr: false },
);

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

export default function NavReportsPage() {
  const t = useTranslations("NavReports");
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  const [showModal, setShowModal] = useState(false);
  const [genFund, setGenFund] = useState("");
  const [genFormat, setGenFormat] = useState("html");
  const [genFrom, setGenFrom] = useState("");
  const [genTo, setGenTo] = useState("");
  const [filterFund, setFilterFund] = useState("");
  const [filterStatus, setFilterStatus] = useState("");

  const { data: funds } = useQuery({
    queryKey: ["funds"],
    queryFn: () => getFunds(),
  });

  const {
    data: reportsData,
    isLoading,
    refetch,
  } = useQuery({
    queryKey: ["navReports", filterFund, filterStatus],
    queryFn: () =>
      getNavReportsList(
        session?.accessToken!,
        filterFund || undefined,
        filterStatus || undefined,
      ),
    enabled: !!session?.accessToken,
  });

  const createMutation = useMutation({
    mutationFn: () =>
      createNavReport(
        genFund,
        genFormat,
        session?.accessToken!,
        genFrom || undefined,
        genTo || undefined,
      ),
    onSuccess: () => {
      setShowModal(false);
      refetch();
    },
  });

  const publishMutation = useMutation({
    mutationFn: (id: string) => publishNavReport(id, session?.accessToken!),
    onSuccess: () => refetch(),
  });

  const downloadMutation = useMutation({
    mutationFn: async (id: string) => {
      const blob = await downloadNavReport(id, session?.accessToken!);
      const ext = genFormat || "html";
      await downloadBlob(blob, `SmartFund_NAV_Report_${id.slice(0, 8)}.${ext}`);
    },
  });

  const formatDate = (d: string) =>
    new Date(d).toLocaleDateString("en-GB", {
      day: "2-digit",
      month: "short",
      year: "numeric",
    });

  const items = (reportsData?.items ?? []) as {
    id: string;
    fundId: string;
    fundName: string;
    valuationDate: string;
    format: string;
    status: string;
    title: string;
    createdAtUtc: string;
  }[];

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />

      {/* Actions */}
      <div className="mg-card p-4 flex items-center justify-between gap-3 flex-wrap">
        <div className="flex items-center gap-3 flex-wrap">
          <select
            className={`${inputClassName} w-48`}
            value={filterFund}
            onChange={(e) => setFilterFund(e.target.value)}
          >
            <option value="">{t("allFunds")}</option>
            {funds?.map((f) => (
              <option key={f.code} value={f.code}>
                {f.code}
              </option>
            ))}
          </select>
          <select
            className={`${inputClassName} w-36`}
            value={filterStatus}
            onChange={(e) => setFilterStatus(e.target.value)}
          >
            <option value="">{t("allStatuses")}</option>
            <option value="Draft">{t("draft")}</option>
            <option value="Published">{t("published")}</option>
          </select>
        </div>
        <button
          onClick={() => setShowModal(true)}
          className="mg-btn-primary inline-flex items-center gap-2"
        >
          <Plus className="h-4 w-4" />
          {t("generateReport")}
        </button>
      </div>

      {/* Report list */}
      <div className="mg-card p-4">
        {isLoading ? (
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
                  <th className="px-3 py-2">{t("format")}</th>
                  <th className="px-3 py-2">{t("status")}</th>
                  <th className="px-3 py-2">{t("created")}</th>
                  <th className="px-3 py-2">{t("actions")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border)]">
                {items.map((r) => (
                  <tr
                    key={r.id}
                    className="hover:bg-[var(--mg-border-ghost)]/40"
                  >
                    <td className="px-3 py-2">
                      {r.fundId} — {r.fundName}
                    </td>
                    <td className="px-3 py-2">{formatDate(r.valuationDate)}</td>
                    <td className="px-3 py-2 uppercase">{r.format}</td>
                    <td className="px-3 py-2">
                      {r.status === "Published" ? (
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
                    <td className="px-3 py-2 text-[var(--mg-text-muted)]">
                      {formatDate(r.createdAtUtc)}
                    </td>
                    <td className="px-3 py-2">
                      <div className="flex gap-1">
                        <button
                          onClick={() => downloadMutation.mutate(r.id)}
                          disabled={downloadMutation.isPending}
                          title={t("download")}
                          className="mg-btn-secondary inline-flex items-center gap-1 px-2 py-1 text-xs"
                        >
                          <Download className="h-3.5 w-3.5" />
                        </button>
                        {r.status === "Draft" && (
                          <button
                            onClick={() => publishMutation.mutate(r.id)}
                            disabled={publishMutation.isPending}
                            title={t("publish")}
                            className="mg-btn-primary inline-flex items-center gap-1 px-2 py-1 text-xs"
                          >
                            {publishMutation.isPending ? (
                              <Loader2 className="h-3.5 w-3.5 animate-spin" />
                            ) : (
                              <Send className="h-3.5 w-3.5" />
                            )}
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Generate Modal */}
      {showModal && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-[var(--mg-overlay)] p-4"
          onClick={() => setShowModal(false)}
        >
          <div
            className="mg-card w-full max-w-md p-6"
            onClick={(e) => e.stopPropagation()}
          >
            <h3 className="mb-4 text-lg font-semibold">
              {t("generateReport")}
            </h3>
            <div className="space-y-3">
              <div>
                <label className="mb-1 text-sm font-medium">{t("fund")}</label>
                <select
                  className={inputClassName}
                  value={genFund}
                  onChange={(e) => setGenFund(e.target.value)}
                >
                  <option value="">{t("selectFund")}</option>
                  {funds?.map((f) => (
                    <option key={f.code} value={f.code}>
                      {f.code} — {f.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="mb-1 text-sm font-medium">
                    {t("fromDate")}
                  </label>
                  <input
                    type="date"
                    className={inputClassName}
                    value={genFrom}
                    onChange={(e) => setGenFrom(e.target.value)}
                  />
                </div>
                <div>
                  <label className="mb-1 text-sm font-medium">
                    {t("toDate")}
                  </label>
                  <input
                    type="date"
                    className={inputClassName}
                    value={genTo}
                    onChange={(e) => setGenTo(e.target.value)}
                  />
                </div>
              </div>
              <div>
                <label className="mb-1 text-sm font-medium">
                  {t("format")}
                </label>
                <select
                  className={inputClassName}
                  value={genFormat}
                  onChange={(e) => setGenFormat(e.target.value)}
                >
                  <option value="html">HTML</option>
                  <option value="pdf">PDF</option>
                  <option value="xlsx">Excel</option>
                </select>
              </div>
            </div>
            <div className="mt-6 flex justify-end gap-2">
              <button
                onClick={() => setShowModal(false)}
                className="mg-btn-secondary px-4 py-2"
              >
                {t("cancel")}
              </button>
              <button
                onClick={() => createMutation.mutate()}
                disabled={!genFund || createMutation.isPending}
                className="mg-btn-primary px-4 py-2"
              >
                {createMutation.isPending ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : (
                  t("generate")
                )}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
