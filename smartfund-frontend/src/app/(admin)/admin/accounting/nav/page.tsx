"use client";

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import dynamic from "next/dynamic";
import { useTranslations } from "next-intl";
import {
  AlertCircle,
  BarChart3,
  Building2,
  Calculator,
  Calendar,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  Download,
  Eye,
  FileSpreadsheet,
  FileText,
  Globe,
  Filter,
  History,
  Inbox,
  Layers,
  Loader2,
  Percent,
  TrendingDown,
  Wallet,
  X,
} from "lucide-react";
import {
  calculateNav,
  getNavResults,
  CalculateNavRequest,
  type NavCalculationDto,
} from "@/lib/api/accounting";
import { exportNavReport } from "@/lib/api/admin/funds";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import {
  downloadBlob,
  reportFilename,
  type ExportFormat,
} from "@/lib/export-utils";
import { useSession } from "next-auth/react";

const PageHeader = dynamic(
  () => import("@/components/layout/page-header").then((mod) => mod.PageHeader),
  { ssr: false },
);

function formatNavDate(
  iso: string | undefined | null,
  naText: string = "N/A",
): string {
  if (iso == null || iso === "") return naText;
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? naText : d.toLocaleDateString();
}

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-[var(--mg-text-primary)] shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

export default function AccountingNavPage() {
  const t = useTranslations("Nav");
  const queryClient = useQueryClient();
  const [selectedDate, setSelectedDate] = useState<string>(() => {
    const today = new Date();
    return today.toISOString().split("T")[0];
  });
  const [fundCode, setFundCode] = useState<string>("");
  /** Empty = show all NAV runs; otherwise filter history by fund code (matches stored fund_id). */
  const [historyFilterFundCode, setHistoryFilterFundCode] =
    useState<string>("");
  const [calculationResult, setCalculationResult] =
    useState<NavCalculationDto | null>(null);
  const [error, setError] = useState<string>("");
  const [selectedDetail, setSelectedDetail] =
    useState<NavCalculationDto | null>(null);

  // ---- Export state ----
  const [exportFundCode, setExportFundCode] = useState<string>("");
  const [exportFromDate, setExportFromDate] = useState<string>("");
  const [exportToDate, setExportToDate] = useState<string>("");
  const { data: session } = useSession();
  const [exporting, setExporting] = useState(false);

  const fundsQuery = useFundsSummary();
  const funds = useMemo(
    () =>
      (fundsQuery.data ?? []).map((fund) => ({
        id: fund.fundId,
        code: fund.fundId,
        name: fund.name,
      })),
    [fundsQuery.data],
  );
  const fundsLoading = fundsQuery.isLoading;

  // Fetch NAV calculation history (all funds by default; optional fundCode filter)
  const { data: recentCalculations, isLoading: navResultsLoading } = useQuery({
    queryKey: ["navResults", historyFilterFundCode, session?.accessToken],
    queryFn: () =>
      getNavResults({
        maxResultCount: 500,
        ...(historyFilterFundCode.trim()
          ? { fundCode: historyFilterFundCode.trim() }
          : {}),
      }, session?.accessToken as string | undefined),
    enabled: Boolean(session?.accessToken),
  });

  // Mutation for triggering calculation
  const calculateMutation = useMutation({
    mutationFn: (request: CalculateNavRequest) =>
      calculateNav(request, session?.accessToken as string),
    onSuccess: (data) => {
      setCalculationResult(data);
      setError("");
      // Invalidate and refetch recent calculations
      queryClient.invalidateQueries({ queryKey: ["navResults"] });
    },
    onError: (err: Error) => {
      setError(err.message);
      setCalculationResult(null);
    },
  });

  const handleCalculate = () => {
    if (!session?.accessToken) {
      setError("Authentication required");
      return;
    }
    if (!fundCode.trim()) {
      setError(t("selectFund"));
      return;
    }
    const request: CalculateNavRequest = {
      tradingDate: new Date(selectedDate).toISOString(),
      fundCode,
    };
    calculateMutation.mutate(request);
  };

  const mergedRecentItems = useMemo(() => {
    const fromApi = recentCalculations?.items ?? [];
    if (!calculationResult) return fromApi;
    const filter = historyFilterFundCode.trim();
    if (filter && calculationResult.fundCode !== filter) return fromApi;
    if (fromApi.some((x) => x.id === calculationResult.id)) return fromApi;
    return [calculationResult, ...fromApi];
  }, [recentCalculations, calculationResult, historyFilterFundCode]);

  const handleViewDetails = (item: NavCalculationDto) => {
    setSelectedDetail(item);
  };

  const handleExport = async (format: ExportFormat) => {
    if (!session?.accessToken || !exportFundCode.trim()) return;
    setExporting(true);
    setError("");
    try {
      const blob = await exportNavReport(
        exportFundCode.trim(),
        format,
        session.accessToken,
        exportFromDate.trim() || undefined,
        exportToDate.trim() || undefined,
      );
      const filename = reportFilename("NAV", exportFundCode.trim(), format);
      await downloadBlob(blob, filename);
    } catch (err) {
      console.error("NAV export failed", err);
      setError(t("exportFailed"));
    } finally {
      setExporting(false);
    }
  };

  const selectedExportFund = funds?.find((f) => f.code === exportFundCode);

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />

      {/* ─── Section 1: Calculate NAV ─── */}
      <div className="mg-card p-6">
        <div className="mb-4 flex items-center gap-2">
          <Calculator
            className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]"
            aria-hidden
          />
          <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">
            {t("calculate")}
          </h3>
        </div>
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Calendar
                className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]"
                aria-hidden
              />
              {t("tradingDate")}
            </label>
            <input
              type="date"
              className={inputClassName}
              value={selectedDate}
              onChange={(e) => setSelectedDate(e.target.value)}
            />
          </div>
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Building2
                className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]"
                aria-hidden
              />
              {t("fund")}
            </label>
            <select
              className={inputClassName}
              value={fundCode}
              onChange={(e) => setFundCode(e.target.value)}
              disabled={fundsLoading}
            >
              <option value="">{t("selectFund")}</option>
              {funds?.map((fund) => (
                <option key={`${fund.code}-${fund.id}`} value={fund.code}>
                  {fund.code} - {fund.name}
                </option>
              ))}
            </select>
          </div>
        </div>
        <div className="mt-6">
          <button
            type="button"
            onClick={handleCalculate}
            disabled={calculateMutation.isPending || !fundCode}
            className="mg-btn-primary inline-flex items-center gap-2 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {calculateMutation.isPending ? (
              <Loader2 className="h-4 w-4 shrink-0 animate-spin" aria-hidden />
            ) : (
              <Calculator className="h-4 w-4 shrink-0" aria-hidden />
            )}
            {calculateMutation.isPending ? t("calculating") : t("calculate")}
          </button>
        </div>
        {calculateMutation.error && (
          <div className="mt-4 flex gap-3 rounded-md border border-red-600/40 bg-red-500/10 p-3 text-red-900 dark:border-red-700 dark:bg-red-950/40 dark:text-red-200">
            <AlertCircle
              className="mt-0.5 h-5 w-5 shrink-0 text-red-600 dark:text-red-400"
              aria-hidden
            />
            <span>{calculateMutation.error.message}</span>
          </div>
        )}
        {calculationResult && (
          <div className="mt-6 rounded-md border border-emerald-600/35 bg-emerald-500/[0.08] p-4 dark:border-green-700/60 dark:bg-green-950/25">
            <h4 className="flex items-center gap-2 text-lg font-semibold text-emerald-900 dark:text-green-300">
              <CheckCircle2 className="h-5 w-5 shrink-0" aria-hidden />
              {t("calculationSuccessful")}
            </h4>
            <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="flex items-start gap-2">
                <Wallet
                  className="mt-0.5 h-4 w-4 shrink-0 text-emerald-700 dark:text-green-400"
                  aria-hidden
                />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">
                    {t("totalAssets")}
                  </div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">
                    {calculationResult.totalAssets.toLocaleString()}
                  </strong>
                </div>
              </div>
              <div className="flex items-start gap-2">
                <TrendingDown
                  className="mt-0.5 h-4 w-4 shrink-0 text-red-700 dark:text-red-400"
                  aria-hidden
                />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">
                    {t("totalLiabilities")}
                  </div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">
                    {calculationResult.totalLiabilities.toLocaleString()}
                  </strong>
                </div>
              </div>
              <div className="flex items-start gap-2">
                <Layers
                  className="mt-0.5 h-4 w-4 shrink-0 text-sky-700 dark:text-sky-400"
                  aria-hidden
                />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">
                    {t("outstandingShares")}
                  </div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">
                    {calculationResult.outstandingShares.toLocaleString()}
                  </strong>
                </div>
              </div>
              <div className="flex items-start gap-2">
                <Percent
                  className="mt-0.5 h-4 w-4 shrink-0 text-violet-700 dark:text-purple-400"
                  aria-hidden
                />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">
                    {t("navPerShare")}
                  </div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">
                    {calculationResult.navPerShare.toLocaleString()}
                  </strong>
                </div>
              </div>
            </div>
            <p className="mt-3 flex items-start gap-1.5 text-sm text-[var(--mg-text-secondary)]">
              <ClipboardList
                className="mt-0.5 h-4 w-4 shrink-0 opacity-70"
                aria-hidden
              />
              <span className="font-mono text-xs break-all">
                {t("idLabel")}: {calculationResult.id}
              </span>
            </p>
          </div>
        )}
      </div>

      {/* ─── Section 2: NAV Report Export ─── */}
      <div className="mg-card p-6">
        <div className="mb-4 flex items-center gap-2">
          <Download
            className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]"
            aria-hidden
          />
          <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">
            {t("exportReport")}
          </h3>
        </div>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {/* Fund selector */}
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Building2
                className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]"
                aria-hidden
              />
              {t("fund")}
            </label>
            <select
              className={inputClassName}
              value={exportFundCode}
              onChange={(e) => setExportFundCode(e.target.value)}
              disabled={fundsLoading}
            >
              <option value="">{t("selectFund")}</option>
              {funds?.map((fund) => (
                <option key={`exp-${fund.code}`} value={fund.code}>
                  {fund.code} - {fund.name}
                </option>
              ))}
            </select>
          </div>

          {/* From date */}
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Calendar
                className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]"
                aria-hidden
              />
              {t("fromDate")}
            </label>
            <input
              type="date"
              className={inputClassName}
              value={exportFromDate}
              onChange={(e) => setExportFromDate(e.target.value)}
            />
          </div>

          {/* To date */}
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Calendar
                className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]"
                aria-hidden
              />
              {t("toDate")}
            </label>
            <input
              type="date"
              className={inputClassName}
              value={exportToDate}
              onChange={(e) => setExportToDate(e.target.value)}
            />
          </div>

          {/* Format selector (button group) */}
          <div>
            <label className="mb-1 text-sm font-medium text-[var(--mg-text-primary)]">
              {t("format")}
            </label>
            <div className="flex gap-1">
              <button
                type="button"
                onClick={() => handleExport("pdf")}
                disabled={exporting || !exportFundCode.trim()}
                title={t("exportPdf")}
                className="mg-btn-secondary inline-flex flex-1 items-center justify-center gap-1 px-3 py-2 text-xs disabled:opacity-50"
              >
                {exporting ? (
                  <Loader2 className="h-3.5 w-3.5 animate-spin" />
                ) : (
                  <FileText className="h-3.5 w-3.5" />
                )}
                {t("pdf")}
              </button>
              <button
                type="button"
                onClick={() => handleExport("xlsx")}
                disabled={exporting || !exportFundCode.trim()}
                title={t("exportExcel")}
                className="mg-btn-secondary inline-flex flex-1 items-center justify-center gap-1 px-3 py-2 text-xs disabled:opacity-50"
              >
                <FileSpreadsheet className="h-3.5 w-3.5" />
                {t("excel")}
              </button>
              <button
                type="button"
                onClick={() => handleExport("csv")}
                disabled={exporting || !exportFundCode.trim()}
                title={t("exportCsv")}
                className="mg-btn-secondary inline-flex flex-1 items-center justify-center gap-1 px-3 py-2 text-xs disabled:opacity-50"
              >
                <Download className="h-3.5 w-3.5" />
                {t("csv")}
              </button>
              <button
                type="button"
                onClick={() => handleExport("html")}
                disabled={exporting || !exportFundCode.trim()}
                title={t("exportHtml")}
                className="mg-btn-secondary inline-flex flex-1 items-center justify-center gap-1 px-3 py-2 text-xs disabled:opacity-50"
              >
                <Globe className="h-3.5 w-3.5" />
                {t("html")}
              </button>
            </div>
          </div>
        </div>

        {selectedExportFund && (
          <p className="mt-3 text-xs text-[var(--mg-text-muted)]">
            {t("exportingFor")}{" "}
            <span className="font-semibold text-[var(--mg-text-primary)]">
              {selectedExportFund.code}
            </span>{" "}
            — {selectedExportFund.name}
            {exportFromDate || exportToDate ? (
              <>
                {" "}
                · {exportFromDate || t("earliest")} →{" "}
                {exportToDate || t("latest")}
              </>
            ) : (
              t("allDates")
            )}
          </p>
        )}
        {error && (
          <div className="mt-4 flex gap-3 rounded-md border border-red-600/40 bg-red-500/10 p-3 text-red-900 dark:border-red-700 dark:bg-red-950/40 dark:text-red-200">
            <AlertCircle
              className="mt-0.5 h-5 w-5 shrink-0 text-red-600 dark:text-red-400"
              aria-hidden
            />
            <span>{error}</span>
          </div>
        )}
      </div>

      {/* ─── Section 3: Recent Calculations Table ─── */}
      <div className="mg-card p-6">
        <div className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div className="flex items-center gap-2">
            <History
              className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]"
              aria-hidden
            />
            <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">
              {t("recentCalculations")}
            </h3>
          </div>
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Filter
                className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]"
                aria-hidden
              />
              {t("filterByFund")}
            </label>
            <select
              className={`${inputClassName} min-w-[180px]`}
              value={historyFilterFundCode}
              onChange={(e) => setHistoryFilterFundCode(e.target.value)}
              disabled={fundsLoading}
              aria-label={t("filterByFund")}
            >
              <option value="">{t("allFunds")}</option>
              {funds?.map((fund) => (
                <option key={fund.code} value={fund.code}>
                  {fund.code}
                </option>
              ))}
            </select>
          </div>
        </div>
        {navResultsLoading ? (
          <div className="flex items-center gap-2 py-6 text-[var(--mg-text-secondary)]">
            <Loader2 className="h-5 w-5 shrink-0 animate-spin" aria-hidden />
            <span>{t("loading")}</span>
          </div>
        ) : mergedRecentItems.length === 0 ? (
          <div className="flex flex-col items-center gap-2 py-10 text-center">
            <Inbox
              className="h-12 w-12 text-[var(--mg-text-muted)] opacity-50"
              aria-hidden
            />
            <p className="text-[var(--mg-text-secondary)]">
              {t("noRecentCalculations")}
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border)]">
              <thead>
                <tr className="text-left text-sm font-semibold text-[var(--mg-text-secondary)]">
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      {t("fund")}
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      {t("tradingDate")}
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      {t("totalAssets")}
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      {t("totalLiabilities")}
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      {t("shares")}
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      {t("navPerShareShort")}
                    </span>
                  </th>
                  <th className="w-14 px-2 py-3 text-center" scope="col">
                    <span className="sr-only">{t("viewDetails")}</span>
                    <Eye
                      className="mx-auto h-4 w-4 text-[var(--mg-text-muted)]"
                      aria-hidden
                    />
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border)] text-[var(--mg-text-primary)]">
                {mergedRecentItems.map((item) => (
                  <tr
                    key={item.id}
                    className="hover:bg-[var(--mg-border-ghost)]/80"
                  >
                    <td className="px-4 py-3">{item.fundCode}</td>
                    <td className="px-4 py-3 mg-data">
                      {formatNavDate(item.calculationDate, t("na"))}
                    </td>
                    <td className="px-4 py-3 mg-data">
                      {item.totalAssets.toLocaleString()}
                    </td>
                    <td className="px-4 py-3 mg-data">
                      {item.totalLiabilities.toLocaleString()}
                    </td>
                    <td className="px-4 py-3 mg-data">
                      {item.outstandingShares.toLocaleString()}
                    </td>
                    <td className="px-4 py-3 mg-data">
                      {item.navPerShare.toLocaleString()}
                    </td>
                    <td className="px-2 py-2 text-center">
                      <button
                        type="button"
                        onClick={() => handleViewDetails(item)}
                        className="inline-flex items-center justify-center rounded-lg p-2 text-sky-700 hover:bg-sky-500/15 dark:text-sky-400 dark:hover:bg-sky-500/10"
                        title={t("viewDetails")}
                        aria-label={`${t("viewDetails")} for ${item.fundCode}`}
                      >
                        <Eye className="h-5 w-5" aria-hidden />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Details Modal */}
      {selectedDetail && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[var(--mg-overlay)]"
          onClick={() => setSelectedDetail(null)}
        >
          <div
            className="mg-card max-w-2xl w-full p-6 bg-[var(--mg-bg-elevated)] shadow-[var(--mg-shadow-float)]"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="mb-4 flex items-center justify-between gap-3">
              <h3 className="flex items-center gap-2 text-xl font-bold text-[var(--mg-text-primary)]">
                {t("calculationDetails")}
              </h3>
              <button
                type="button"
                onClick={() => setSelectedDetail(null)}
                className="rounded-md p-2 text-[var(--mg-text-muted)] hover:bg-[var(--mg-border-ghost)] hover:text-[var(--mg-text-primary)]"
                aria-label="Close"
              >
                <X className="h-5 w-5" aria-hidden />
              </button>
            </div>
            <div className="space-y-6">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <ClipboardList
                      className="h-3.5 w-3.5 shrink-0"
                      aria-hidden
                    />
                    {t("id")}
                  </p>
                  <p className="truncate font-mono text-sm text-[var(--mg-text-primary)]">
                    {selectedDetail.id}
                  </p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <Building2 className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    {t("fundCode")}
                  </p>
                  <p className="text-[var(--mg-text-primary)]">
                    {selectedDetail.fundCode}
                  </p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <Building2 className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    {t("fundId")}
                  </p>
                  <p className="font-mono text-sm text-[var(--mg-text-primary)]">
                    {selectedDetail.fundId}
                  </p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    {t("calculationDate")}
                  </p>
                  <p className="text-[var(--mg-text-primary)]">
                    {selectedDetail.calculationDate
                      ? new Date(
                          selectedDetail.calculationDate,
                        ).toLocaleString()
                      : "N/A"}
                  </p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <Calendar className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    {t("tradingDate")}
                  </p>
                  <p className="text-[var(--mg-text-primary)]">
                    {formatNavDate(selectedDetail.calculationDate, t("na"))}
                  </p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <CheckCircle2
                      className="h-3.5 w-3.5 shrink-0"
                      aria-hidden
                    />
                    {t("status")}
                  </p>
                  <span
                    className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                      selectedDetail.status === "Completed"
                        ? "bg-emerald-500/15 text-emerald-800 dark:bg-green-900/80 dark:text-green-300"
                        : selectedDetail.status === "Failed"
                          ? "bg-red-500/15 text-red-800 dark:bg-red-900/80 dark:text-red-300"
                          : "bg-amber-500/15 text-amber-900 dark:bg-yellow-900/80 dark:text-yellow-200"
                    }`}
                  >
                    {selectedDetail.status}
                  </span>
                </div>
              </div>
              <div className="border-t border-[var(--mg-border)] pt-4">
                <h4 className="mb-3 flex items-center gap-2 text-lg font-semibold text-[var(--mg-text-primary)]">
                  <BarChart3
                    className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]"
                    aria-hidden
                  />
                  {t("financials")}
                </h4>
                <div className="grid grid-cols-2 gap-4 md:grid-cols-4">
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      {t("totalAssets")}
                    </p>
                    <p className="text-2xl font-bold text-emerald-700 dark:text-green-300 mg-data">
                      {selectedDetail.totalAssets.toLocaleString(undefined, {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2,
                      })}
                    </p>
                  </div>
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      {t("totalLiabilities")}
                    </p>
                    <p className="text-2xl font-bold text-red-700 dark:text-red-300 mg-data">
                      {selectedDetail.totalLiabilities.toLocaleString(
                        undefined,
                        { minimumFractionDigits: 2, maximumFractionDigits: 2 },
                      )}
                    </p>
                  </div>
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      {t("outstandingShares")}
                    </p>
                    <p className="text-2xl font-bold text-sky-700 dark:text-blue-300 mg-data">
                      {selectedDetail.outstandingShares.toLocaleString(
                        undefined,
                        { minimumFractionDigits: 2, maximumFractionDigits: 2 },
                      )}
                    </p>
                  </div>
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      {t("navPerShare")}
                    </p>
                    <p className="text-2xl font-bold text-violet-700 dark:text-purple-300 mg-data">
                      {selectedDetail.navPerShare.toLocaleString(undefined, {
                        minimumFractionDigits: 4,
                        maximumFractionDigits: 4,
                      })}
                    </p>
                  </div>
                </div>
              </div>
            </div>
            <div className="mt-6 flex justify-end">
              <button
                type="button"
                onClick={() => setSelectedDetail(null)}
                className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2"
              >
                <X className="h-4 w-4" aria-hidden />
                Close
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
