"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Select } from "antd";
import {
  RefreshCw,
  Download,
  FileSpreadsheet,
  FileText,
  Globe,
  Shuffle,
  Building,
  Wallet,
  Landmark,
  BarChart3,
  HelpCircle,
  Layers,
  Loader2,
} from "lucide-react";
import { useSession } from "next-auth/react";
import {
  downloadBlob,
  reportFilename,
  type ExportFormat,
} from "@/lib/export-utils";
import { exportPortfolioReport } from "@/lib/api/admin/funds";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useTradingPortfolios } from "@/features/trading/queries/use-trading-portfolios";
import { useTradingPositions } from "@/features/trading/queries/use-trading-positions";
import { useTradingPortfolioValuationPreviewMutation } from "@/features/trading/queries/use-trading-valuation";
import {
  useCreateTradingMoneyFlowMutation,
  useTradingCashBalance,
  useTradingMoneyFlows,
} from "@/features/trading/queries/use-trading-money";
import { MoneyInput } from "@/components/money-input";
import { FundRagPanel } from "@/features/admin-ops/components/fund-rag-panel";
import type {
  PortfolioValuationPreview,
  TradingMoneyFlow,
  TradingPosition,
} from "@/lib/api/admin/types";

type HoldingRow = {
  symbol: string;
  assetClass: string;
  quantity: number;
  avgCost: number | null;
  lastPrice: number | null;
  marketValue: number;
  costBasis: number | null;
  unrealizedPnL: number | null;
  weight: number;
  quoteAgeSeconds: number | null;
  isStale: boolean;
};

const DONUT_COLORS = [
  "#1d4ed8",
  "#22d3ee",
  "#14b8a6",
  "#a78bfa",
  "#f59e0b",
  "#64748b",
];
const AUTO_REFRESH_MS = 30_000;

function formatCurrency(
  value: number,
  currency: string,
  maxFractionDigits = 0,
) {
  return value.toLocaleString(undefined, {
    style: "currency",
    currency,
    maximumFractionDigits: maxFractionDigits,
  });
}

function formatPercent(value: number, digits = 2) {
  return `${value.toFixed(digits)}%`;
}

function formatDateTimeInput(value: Date) {
  const year = value.getFullYear();
  const month = `${value.getMonth() + 1}`.padStart(2, "0");
  const day = `${value.getDate()}`.padStart(2, "0");
  const hour = `${value.getHours()}`.padStart(2, "0");
  const minute = `${value.getMinutes()}`.padStart(2, "0");
  return `${year}-${month}-${day}T${hour}:${minute}`;
}

function toHoldings(
  positions: TradingPosition[],
  valuation: PortfolioValuationPreview | null,
): HoldingRow[] {
  const valuationMap = new Map(
    (valuation?.positions ?? []).map((p) => [
      p.symbol.toUpperCase(),
      {
        price: p.price,
        value: p.value,
        ageSeconds: p.ageSeconds,
        isStale: p.isStale,
      },
    ]),
  );

  const symbols = new Set<string>();
  positions.forEach((p) => symbols.add(p.symbol.toUpperCase()));
  (valuation?.positions ?? []).forEach((p) =>
    symbols.add(p.symbol.toUpperCase()),
  );

  const totalValue =
    valuation?.totalValue ??
    positions.reduce((sum, p) => {
      const quote = valuationMap.get(p.symbol.toUpperCase());
      return sum + (quote?.value ?? 0);
    }, 0);

  const rows = [...symbols].map((symbol) => {
    const position = positions.find((p) => p.symbol.toUpperCase() === symbol);
    const quote = valuationMap.get(symbol);
    const quantity = position?.quantity ?? 0;
    const avgCost = position?.avgCost ?? null;
    const marketValue = quote?.value ?? 0;
    const costBasis = avgCost != null ? avgCost * quantity : null;
    const unrealizedPnL = costBasis != null ? marketValue - costBasis : null;
    const weight = totalValue > 0 ? (marketValue / totalValue) * 100 : 0;

    return {
      symbol,
      assetClass: position?.assetClass ?? "Stock",
      quantity,
      avgCost,
      lastPrice: quote?.price ?? null,
      marketValue,
      costBasis,
      unrealizedPnL,
      weight,
      quoteAgeSeconds: quote?.ageSeconds ?? null,
      isStale: quote?.isStale ?? false,
    };
  });

  return rows.sort((a, b) => b.marketValue - a.marketValue);
}

export default function AdminFundPortfolioPage() {
  const t = useTranslations("AdminFundPortfolio");
  const fundsQuery = useFundsSummary();
  const [fundId, setFundId] = React.useState<string | null>(null);
  const portfoliosQuery = useTradingPortfolios(fundId);

  React.useEffect(() => {
    if (!fundId && fundsQuery.data && fundsQuery.data.length > 0) {
      setFundId(fundsQuery.data[0].fundId);
    }
  }, [fundId, fundsQuery.data]);

  const selectedFund =
    fundsQuery.data?.find((fund) => fund.fundId === fundId) ?? null;
  const portfolioCount = portfoliosQuery.data?.length ?? 0;
  const portfolioId =
    portfolioCount === 1
      ? (portfoliosQuery.data?.[0]?.portfolioId ?? null)
      : null;
  const portfolioName =
    portfolioCount === 1 ? (portfoliosQuery.data?.[0]?.name ?? null) : null;

  const positionsQuery = useTradingPositions(portfolioId);
  const portfolioCurrency =
    portfoliosQuery.data?.[0]?.baseCurrency ??
    selectedFund?.currency ??
    "VND";
  const cashBalanceQuery = useTradingCashBalance(portfolioId, {
    currency: portfolioCurrency,
  });
  const moneyFlowsQuery = useTradingMoneyFlows(portfolioId, { limit: 12 });
  const valuationMutation =
    useTradingPortfolioValuationPreviewMutation(portfolioId);
  const createMoneyFlowMutation =
    useCreateTradingMoneyFlowMutation(portfolioId);
  const { mutateAsync: previewValuation } = valuationMutation;
  const [valuation, setValuation] =
    React.useState<PortfolioValuationPreview | null>(null);
  const [valuationError, setValuationError] = React.useState<string | null>(
    null,
  );
  const [isRefreshing, setIsRefreshing] = React.useState(false);
  const { data: session } = useSession();
  const [isExporting, setIsExporting] = React.useState(false);
  const [moneyFlowType, setMoneyFlowType] = React.useState<
    "CapitalContribution" | "CapitalWithdrawal"
  >("CapitalContribution");
  const [flowAmount, setFlowAmount] = React.useState("");
  const [flowDate, setFlowDate] = React.useState(() =>
    formatDateTimeInput(new Date()),
  );
  const [flowSource, setFlowSource] = React.useState("");
  const [flowReason, setFlowReason] = React.useState("");
  const [flowNotes, setFlowNotes] = React.useState("");
  const [flowError, setFlowError] = React.useState<string | null>(null);

  const handleExport = async (format: ExportFormat) => {
    if (!portfolioId || !session?.accessToken) return;
    setIsExporting(true);
    try {
      const blob = await exportPortfolioReport(
        portfolioId,
        format,
        session.accessToken,
      );
      const filename = reportFilename(
        "Portfolio",
        portfolioId.slice(0, 8),
        format,
        new Date().toISOString().split("T")[0],
      );
      await downloadBlob(blob, filename);
    } catch (err) {
      console.error("Portfolio export failed", err);
    } finally {
      setIsExporting(false);
    }
  };

  const refreshValuation = React.useCallback(async () => {
    if (!portfolioId) {
      setValuation(null);
      setValuationError(null);
      return;
    }
    try {
      setIsRefreshing(true);
      const result = await previewValuation();
      setValuation(result);
      setValuationError(null);
    } catch {
      setValuation(null);
      setValuationError(t("failedValuation"));
    } finally {
      setIsRefreshing(false);
    }
  }, [portfolioId, previewValuation, t]);

  React.useEffect(() => {
    void refreshValuation();
  }, [portfolioId, refreshValuation]);

  React.useEffect(() => {
    if (!portfolioId || AUTO_REFRESH_MS <= 0) return;
    const timerId = window.setInterval(() => {
      void refreshValuation();
    }, AUTO_REFRESH_MS);
    return () => window.clearInterval(timerId);
  }, [portfolioId, refreshValuation]);

  const portfolioConstraintMessage =
    !fundId || portfoliosQuery.isLoading
      ? null
      : portfoliosQuery.error
        ? t("failedPortfolioLookup")
      : portfolioCount === 0
        ? t("noPortfolioForFund")
        : portfolioCount > 1
          ? t("multiplePortfoliosForFund")
          : null;

  const holdings = React.useMemo(
    () => toHoldings(positionsQuery.data ?? [], valuation),
    [positionsQuery.data, valuation],
  );

  const totalValue =
    valuation?.totalValue ??
    holdings.reduce((sum, row) => sum + row.marketValue, 0);
  const totalCost = holdings.reduce(
    (sum, row) => sum + (row.costBasis ?? 0),
    0,
  );
  const totalPnL = totalValue - totalCost;
  const staleCount = holdings.filter((h) => h.isStale).length;
  const cashCurrency =
    cashBalanceQuery.data?.currency ??
    portfoliosQuery.data?.[0]?.baseCurrency ??
    selectedFund?.currency ??
    "USD";
  const cashBalance = cashBalanceQuery.data?.balance ?? 0;
  const recentMoneyFlows = moneyFlowsQuery.data ?? [];
  const manualInTotal = recentMoneyFlows
    .filter((flow) => !flow.isSystemGenerated && flow.direction === "In")
    .reduce((sum, flow) => sum + flow.amount, 0);
  const manualOutTotal = recentMoneyFlows
    .filter((flow) => !flow.isSystemGenerated && flow.direction === "Out")
    .reduce((sum, flow) => sum + flow.amount, 0);

  const handleCreateMoneyFlow = async () => {
    if (!portfolioId) return;

    const amount = Number(flowAmount);
    if (!Number.isFinite(amount) || amount <= 0) {
      setFlowError(t("moneyFormInvalidAmount"));
      return;
    }

    if (moneyFlowType === "CapitalContribution" && !flowSource.trim()) {
      setFlowError(t("moneyFormSourceRequired"));
      return;
    }

    if (moneyFlowType === "CapitalWithdrawal" && !flowReason.trim()) {
      setFlowError(t("moneyFormReasonRequired"));
      return;
    }

    setFlowError(null);
    try {
      await createMoneyFlowMutation.mutateAsync({
        entryType: moneyFlowType,
        amount,
        currency: cashCurrency,
        occurredAt: new Date(flowDate).toISOString(),
        source: moneyFlowType === "CapitalContribution" ? flowSource : null,
        reason: moneyFlowType === "CapitalWithdrawal" ? flowReason : null,
        notes: flowNotes || null,
      });
      setFlowAmount("");
      setFlowSource("");
      setFlowReason("");
      setFlowNotes("");
      setFlowDate(formatDateTimeInput(new Date()));
    } catch (error) {
      setFlowError(
        error instanceof Error ? error.message : t("moneyFormSubmitFailed"),
      );
    }
  };
  const topFive = holdings.slice(0, 5);
  const othersWeight = Math.max(
    0,
    100 - topFive.reduce((sum, row) => sum + row.weight, 0),
  );
  const donutSlices = [
    ...topFive.map((row, idx) => ({
      label: row.symbol,
      weight: row.weight,
      color: DONUT_COLORS[idx % DONUT_COLORS.length],
    })),
    ...(othersWeight > 0
      ? [{ label: t("others"), weight: othersWeight, color: DONUT_COLORS[5] }]
      : []),
  ].filter((slice) => slice.weight > 0);

  const barChartData = holdings.slice(0, 8).map((row) => ({
    symbol: row.symbol,
    marketValue: row.marketValue,
  }));

  const lineChartData = holdings
    .slice(0, 12)
    .reduce<{ symbol: string; cumulativeWeight: number }[]>((acc, row) => {
      const prev = acc.length > 0 ? acc[acc.length - 1].cumulativeWeight : 0;
      acc.push({
        symbol: row.symbol,
        cumulativeWeight: prev + row.weight,
      });
      return acc;
    }, []);
  const ragContext = React.useMemo(
    () => ({
      portfolioId: portfolioId ?? undefined,
      symbols: holdings.slice(0, 10).map((h) => h.symbol),
      asOf: valuation?.asOf,
      view: "holdings" as const,
    }),
    [portfolioId, holdings, valuation?.asOf],
  );

  return (
    <section className="space-y-6">
      <div className="flex flex-col gap-1">
        <h2 className="mg-heading-lg tracking-tight">
          {t("title")}
        </h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {t("subtitle")}
        </p>
      </div>

      <div className="mg-card space-y-5">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[1.7fr_1fr_1fr]">
          <div className="space-y-1.5 min-w-0">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("fund")}
            </label>
            <div className="sf-antd-select min-w-0">
              <Select
                className="w-full"
                showSearch
                placeholder={
                  fundsQuery.isLoading ? t("loadingFunds") : t("selectFund")
                }
                value={fundId ?? undefined}
                onChange={setFundId}
                optionFilterProp="label"
                filterOption={(input, option) => {
                  const label = String(option?.label ?? "").toLowerCase();
                  return label.includes(input.toLowerCase());
                }}
                options={(fundsQuery.data ?? []).map((f) => ({
                  value: f.fundId,
                  label: `${f.fundId} • ${f.name}`,
                }))}
              />
            </div>
          </div>

          <div className="space-y-1.5 min-w-0">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("portfolio")}
            </label>
            <div className="h-10 flex items-center gap-2 w-full min-w-0 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4">
              {fundId && portfoliosQuery.isLoading ? (
                <div className="w-4 h-4 rounded-full border-2 border-[var(--mg-border-strong)] border-t-white animate-spin" />
              ) : fundId && portfoliosQuery.error ? (
                <span className="text-xs text-rose-400 truncate">
                  {t("failedPortfolioLookup")}
                </span>
              ) : portfolioId ? (
                <>
                  <span className="text-xs text-[var(--mg-text-primary)] font-bold shrink-0">
                    {portfolioId.slice(0, 8)}
                  </span>
                  <span className="text-[10px] text-[var(--mg-text-muted)] truncate">
                    {portfolioName ?? t("portfolioResolved")}
                  </span>
                </>
              ) : (
                <span className="text-xs text-[var(--mg-text-muted)] truncate">
                  {fundId ? t("noPortfolioForFund") : t("selectFundFirst")}
                </span>
              )}
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("actions")}
            </label>
            <div className="flex items-center gap-2">
              <button
                className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                onClick={() => void refreshValuation()}
                disabled={!portfolioId || isRefreshing}
              >
                <RefreshCw
                  className={`w-3.5 h-3.5 ${isRefreshing ? "animate-spin" : ""}`}
                />
                {t("refresh")}
              </button>
              <button
                className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                disabled
                title={t("comingSoon")}
              >
                <Shuffle className="w-3.5 h-3.5" />
                {t("rebalance")}
              </button>
              {isExporting ? (
                <button
                  className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                  disabled
                >
                  <Loader2 className="w-3.5 h-3.5 animate-spin" />
                  {t("exportReport")}
                </button>
              ) : (
                <>
                  <button
                    className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                    onClick={() => void handleExport("pdf")}
                    disabled={!portfolioId}
                    title="PDF"
                  >
                    <FileText className="w-3.5 h-3.5" />
                    PDF
                  </button>
                  <button
                    className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                    onClick={() => void handleExport("xlsx")}
                    disabled={!portfolioId}
                    title="Excel"
                  >
                    <FileSpreadsheet className="w-3.5 h-3.5" />
                    Excel
                  </button>
                  <button
                    className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                    onClick={() => void handleExport("csv")}
                    disabled={!portfolioId}
                    title="CSV"
                  >
                    <Download className="w-3.5 h-3.5" />
                    CSV
                  </button>
                  <button
                    className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center gap-2 disabled:opacity-50"
                    onClick={() => void handleExport("html")}
                    disabled={!portfolioId}
                    title="HTML Report"
                  >
                    <Globe className="w-3.5 h-3.5" />
                    HTML
                  </button>
                </>
              )}
            </div>
          </div>
        </div>

        {portfolioConstraintMessage && (
          <p
            className={`text-[10px] ${
              portfoliosQuery.error || portfolioCount > 1
                ? "text-rose-400"
                : "text-amber-400"
            }`}
          >
            {portfolioConstraintMessage}
          </p>
        )}
      </div>

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-5">
        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("totalAum")}
          </p>
          <p className="mt-2 text-3xl font-bold text-[var(--mg-text-primary)] mg-data">
            {selectedFund
              ? formatCurrency(totalValue + cashBalance, selectedFund.currency)
              : "—"}
          </p>
          {selectedFund?.aumChange1d != null && (
            <p
              className={`mt-2 text-xs font-semibold ${selectedFund.aumChange1d >= 0 ? "text-emerald-400" : "text-rose-400"}`}
            >
              {selectedFund.aumChange1d >= 0 ? "+" : ""}
              {formatPercent(selectedFund.aumChange1d, 2)} {t("dayChange")}
            </p>
          )}
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("valuation")}
          </p>
          <p className="mt-2 text-3xl font-bold text-[var(--mg-text-primary)] mg-data">
            {selectedFund
              ? formatCurrency(totalValue, selectedFund.currency)
              : "—"}
          </p>
          <p className="mt-2 text-xs text-[var(--mg-text-muted)]">
            {valuation
              ? new Date(valuation.asOf).toLocaleString()
              : t("noValuation")}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("unrealizedPnL")}
          </p>
          <p
            className={`mt-2 text-3xl font-bold mg-data ${totalPnL >= 0 ? "text-emerald-400" : "text-rose-400"}`}
          >
            {selectedFund
              ? formatCurrency(totalPnL, selectedFund.currency)
              : "—"}
          </p>
          <p className="mt-2 text-xs text-[var(--mg-text-muted)]">
            {t("costBasis")}:{" "}
            {selectedFund
              ? formatCurrency(totalCost, selectedFund.currency)
              : "—"}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("positions")}
          </p>
          <p className="mt-2 text-3xl font-bold text-[var(--mg-text-primary)] mg-data">
            {holdings.length}
          </p>
          <p className="mt-2 text-xs text-[var(--mg-text-muted)]">
            {staleCount > 0
              ? t("staleQuotesCount", { count: staleCount })
              : t("freshQuotes")}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("cashBalance")}
          </p>
          <p className="mt-2 text-3xl font-bold text-[var(--mg-text-primary)] mg-data">
            {formatCurrency(cashBalance, cashCurrency)}
          </p>
          <p className="mt-2 text-xs text-[var(--mg-text-muted)]">
            {cashBalanceQuery.data?.updatedAt
              ? t("cashBalanceUpdated", {
                  time: new Date(cashBalanceQuery.data.updatedAt).toLocaleString(),
                })
              : t("cashBalancePending")}
          </p>
        </div>
      </div>

      {(positionsQuery.error || valuationError) && (
        <div className="rounded-lg border border-rose-500/40 bg-rose-500/10 px-4 py-3 text-sm text-[var(--mg-danger)]">
          {positionsQuery.error ? t("failedPositions") : valuationError}
        </div>
      )}

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-[360px_1fr]">
        <div className="mg-card space-y-4">
          <div className="flex items-center justify-between gap-3">
            <div>
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
                {t("moneyManagement")}
              </h3>
              <p className="mt-1 text-xs text-[var(--mg-text-muted)]">
                {t("moneyManagementHint")}
              </p>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <button
              className={`rounded-xl border px-3 py-2 text-xs font-bold ${
                moneyFlowType === "CapitalContribution"
                  ? "border-emerald-400/40 bg-emerald-500/10 text-emerald-300"
                  : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)]"
              }`}
              onClick={() => {
                setMoneyFlowType("CapitalContribution");
                setFlowError(null);
              }}
              type="button"
            >
              {t("moneyIn")}
            </button>
            <button
              className={`rounded-xl border px-3 py-2 text-xs font-bold ${
                moneyFlowType === "CapitalWithdrawal"
                  ? "border-amber-400/40 bg-amber-500/10 text-amber-300"
                  : "border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)]"
              }`}
              onClick={() => {
                setMoneyFlowType("CapitalWithdrawal");
                setFlowError(null);
              }}
              type="button"
            >
              {t("moneyOut")}
            </button>
          </div>

          <div className="grid grid-cols-1 gap-3">
            <label className="space-y-1">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                {t("amount")}
              </span>
              <MoneyInput
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] outline-none"
                value={flowAmount}
                onChange={setFlowAmount}
                placeholder="0"
              />
            </label>

            <label className="space-y-1">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                {t("occurredAt")}
              </span>
              <input
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] outline-none"
                type="datetime-local"
                value={flowDate}
                onChange={(event) => setFlowDate(event.target.value)}
              />
            </label>

            {moneyFlowType === "CapitalContribution" ? (
              <label className="space-y-1">
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  {t("source")}
                </span>
                <input
                  className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] outline-none"
                  value={flowSource}
                  onChange={(event) => setFlowSource(event.target.value)}
                  placeholder={t("sourcePlaceholder")}
                />
              </label>
            ) : (
              <label className="space-y-1">
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  {t("reason")}
                </span>
                <input
                  className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] outline-none"
                  value={flowReason}
                  onChange={(event) => setFlowReason(event.target.value)}
                  placeholder={t("reasonPlaceholder")}
                />
              </label>
            )}

            <label className="space-y-1">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                {t("notes")}
              </span>
              <textarea
                className="min-h-24 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)] outline-none"
                value={flowNotes}
                onChange={(event) => setFlowNotes(event.target.value)}
                placeholder={t("notesPlaceholder")}
              />
            </label>
          </div>

          {flowError ? (
            <p className="text-xs text-rose-400">{flowError}</p>
          ) : null}

          <button
            className="mg-button h-10 px-3 text-xs font-bold inline-flex items-center justify-center gap-2 disabled:opacity-50"
            onClick={() => void handleCreateMoneyFlow()}
            disabled={!portfolioId || createMoneyFlowMutation.isPending}
            type="button"
          >
            {createMoneyFlowMutation.isPending ? (
              <Loader2 className="w-3.5 h-3.5 animate-spin" />
            ) : (
              <Wallet className="w-3.5 h-3.5" />
            )}
            {t("saveMoneyFlow")}
          </button>

          <div className="grid grid-cols-2 gap-3 rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-3">
            <div>
              <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                {t("manualIn")}
              </p>
              <p className="mt-1 text-sm font-bold text-emerald-300 mg-data">
                {formatCurrency(manualInTotal, cashCurrency)}
              </p>
            </div>
            <div>
              <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                {t("manualOut")}
              </p>
              <p className="mt-1 text-sm font-bold text-amber-300 mg-data">
                {formatCurrency(manualOutTotal, cashCurrency)}
              </p>
            </div>
          </div>

          <p className="text-[10px] text-[var(--mg-text-muted)]">
            {t("debtExpenseAnalysis")}
          </p>
        </div>

        <div className="mg-card">
          <div className="flex items-center justify-between gap-3 mb-3">
            <div>
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
                {t("moneyFlowLedger")}
              </h3>
              <p className="mt-1 text-xs text-[var(--mg-text-muted)]">
                {t("moneyFlowLedgerHint")}
              </p>
            </div>
            <span className="text-[10px] font-semibold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("records", { count: recentMoneyFlows.length })}
            </span>
          </div>

          {moneyFlowsQuery.isLoading ? (
            <div className="h-24 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
          ) : recentMoneyFlows.length === 0 ? (
            <p className="py-10 text-center text-sm text-[var(--mg-text-muted)]">
              {portfolioId ? t("noMoneyFlows") : t("selectFundPortfolioHint")}
            </p>
          ) : (
            <div className="overflow-x-auto rounded-xl border border-[var(--mg-border)]">
              <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                <thead className="bg-[var(--mg-surface-hover)]">
                  <tr>
                    <th className="px-4 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("date")}
                    </th>
                    <th className="px-4 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("type")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("amount")}
                    </th>
                    <th className="px-4 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("details")}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                  {recentMoneyFlows.map((flow) => {
                    const detail =
                      flow.entryType === "CapitalContribution"
                        ? flow.source
                        : flow.entryType === "CapitalWithdrawal"
                          ? flow.reason
                          : flow.notes;
                    return (
                      <tr
                        key={flow.entryId}
                        className="hover:bg-[var(--mg-surface-hover)] transition-colors"
                      >
                        <td className="px-4 py-3 text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                          {new Date(flow.occurredAt).toLocaleString()}
                        </td>
                        <td className="px-4 py-3 text-xs">
                          <div className="flex items-center gap-2">
                            <span
                              className={`inline-flex rounded-full px-2 py-1 text-[10px] font-bold uppercase tracking-wider ${
                                flow.direction === "In"
                                  ? "bg-emerald-500/10 text-emerald-300"
                                  : "bg-amber-500/10 text-amber-300"
                              }`}
                            >
                              {flow.direction}
                            </span>
                            <span className="font-bold text-[var(--mg-text-primary)]">
                              {t(`moneyType.${flow.entryType}`)}
                            </span>
                            {flow.isSystemGenerated ? (
                              <span className="text-[9px] font-semibold uppercase tracking-widest text-cyan-300">
                                {t("auto")}
                              </span>
                            ) : null}
                          </div>
                        </td>
                        <td
                          className={`px-4 py-3 text-right text-xs font-bold mg-data ${
                            flow.direction === "In"
                              ? "text-emerald-300"
                              : "text-amber-300"
                          }`}
                        >
                          {flow.direction === "In" ? "+" : "-"}
                          {formatCurrency(flow.amount, flow.currency)}
                        </td>
                        <td className="px-4 py-3 text-xs text-[var(--mg-text-secondary)]">
                          {detail || flow.notes || "—"}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
        <div className="mg-card">
          <div className="flex items-center justify-between mb-3">
            <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
              {t("allocationByAsset")}
            </h3>
            <span className="text-[10px] font-semibold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("topHoldings")}
            </span>
          </div>
          {donutSlices.length === 0 ? (
            <div className="h-64 flex items-center justify-center text-xs text-[var(--mg-text-muted)]">
              {t("noAllocationData")}
            </div>
          ) : (
            <div className="h-64">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie
                    data={donutSlices}
                    dataKey="weight"
                    nameKey="label"
                    cx="50%"
                    cy="50%"
                    innerRadius={55}
                    outerRadius={90}
                    paddingAngle={2}
                  >
                    {donutSlices.map((slice) => (
                      <Cell key={slice.label} fill={slice.color} />
                    ))}
                  </Pie>
                  <Tooltip
                    formatter={(value: number) => formatPercent(value, 2)}
                    contentStyle={{
                      background: "var(--mg-surface)",
                      border: "1px solid var(--mg-border-ghost)",
                      borderRadius: "10px",
                    }}
                    labelStyle={{
                      color: "var(--mg-text-primary)",
                      fontWeight: 600,
                    }}
                    itemStyle={{ color: "var(--mg-text-secondary)" }}
                  />
                </PieChart>
              </ResponsiveContainer>
            </div>
          )}
        </div>

        <div className="mg-card">
          <div className="flex items-center justify-between mb-3">
            <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
              {t("marketValueBySymbol")}
            </h3>
            <span className="text-[10px] font-semibold uppercase tracking-widest text-[var(--mg-text-muted)]">
              Top 8
            </span>
          </div>
          {barChartData.length === 0 ? (
            <div className="h-64 flex items-center justify-center text-xs text-[var(--mg-text-muted)]">
              {t("noAllocationData")}
            </div>
          ) : (
            <div className="h-64">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={barChartData}>
                  <CartesianGrid
                    stroke="rgba(255,255,255,0.08)"
                    vertical={false}
                  />
                  <XAxis
                    dataKey="symbol"
                    tick={{ fill: "#94a3b8", fontSize: 11 }}
                    axisLine={false}
                    tickLine={false}
                  />
                  <YAxis
                    tick={{ fill: "#94a3b8", fontSize: 11 }}
                    axisLine={false}
                    tickLine={false}
                    tickFormatter={(v) => `${(v / 1_000_000).toFixed(1)}M`}
                  />
                  <Tooltip
                    formatter={(value: number) =>
                      selectedFund
                        ? formatCurrency(value, selectedFund.currency)
                        : value.toLocaleString()
                    }
                    contentStyle={{
                      background: "var(--mg-surface)",
                      border: "1px solid var(--mg-border-ghost)",
                      borderRadius: "10px",
                    }}
                    labelStyle={{
                      color: "var(--mg-text-primary)",
                      fontWeight: 600,
                    }}
                    itemStyle={{ color: "var(--mg-text-secondary)" }}
                  />
                  <Bar
                    dataKey="marketValue"
                    radius={[6, 6, 0, 0]}
                    fill="#22d3ee"
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
        </div>

        <div className="mg-card">
          <div className="flex items-center justify-between mb-3">
            <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
              {t("cumulativeExposureCurve")}
            </h3>
            <span className="text-[10px] font-semibold uppercase tracking-widest text-[var(--mg-text-muted)]">
              Top 12
            </span>
          </div>
          {lineChartData.length === 0 ? (
            <div className="h-64 flex items-center justify-center text-xs text-[var(--mg-text-muted)]">
              {t("noAllocationData")}
            </div>
          ) : (
            <div className="h-64">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={lineChartData}>
                  <CartesianGrid
                    stroke="rgba(255,255,255,0.08)"
                    vertical={false}
                  />
                  <XAxis
                    dataKey="symbol"
                    tick={{ fill: "#94a3b8", fontSize: 11 }}
                    axisLine={false}
                    tickLine={false}
                  />
                  <YAxis
                    domain={[0, 100]}
                    tick={{ fill: "#94a3b8", fontSize: 11 }}
                    axisLine={false}
                    tickLine={false}
                    tickFormatter={(v) => `${v}%`}
                  />
                  <Tooltip
                    formatter={(value: number) => formatPercent(value, 2)}
                    contentStyle={{
                      background: "var(--mg-surface)",
                      border: "1px solid var(--mg-border-ghost)",
                      borderRadius: "10px",
                    }}
                    labelStyle={{
                      color: "var(--mg-text-primary)",
                      fontWeight: 600,
                    }}
                    itemStyle={{ color: "var(--mg-text-secondary)" }}
                  />
                  <Line
                    type="monotone"
                    dataKey="cumulativeWeight"
                    stroke="#a78bfa"
                    strokeWidth={2.5}
                    dot={{ r: 2.5, fill: "#a78bfa" }}
                    activeDot={{ r: 4 }}
                  />
                </LineChart>
              </ResponsiveContainer>
            </div>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-[340px_1fr]">
        <div className="mg-card">
          <div className="flex items-center justify-between">
            <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
              {t("allocationByAsset")}
            </h3>
            <span className="text-[10px] font-semibold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("topHoldings")}
            </span>
          </div>
          {donutSlices.length === 0 ? (
            <div className="h-64 flex items-center justify-center text-xs text-[var(--mg-text-muted)]">
              {t("noAllocationData")}
            </div>
          ) : (
            <div className="mt-5">
              <div className="mx-auto h-44 w-44 rounded-full border border-[var(--mg-border)] relative bg-[var(--mg-surface)] flex items-center justify-center">
                <div className="text-center">
                  <p className="text-lg font-bold text-[var(--mg-text-primary)]">
                    {topFive
                      .reduce((sum, row) => sum + row.weight, 0)
                      .toFixed(1)}
                    %
                  </p>
                  <p className="text-[10px] uppercase tracking-widest text-[var(--mg-text-muted)]">
                    {t("top5Exposure")}
                  </p>
                </div>
              </div>
              <div className="mt-5 space-y-2">
                {donutSlices.map((slice) => (
                  <div
                    key={slice.label}
                    className="flex items-center justify-between gap-2 text-xs"
                  >
                    <div className="flex items-center gap-2 min-w-0">
                      <span
                        className="w-2.5 h-2.5 rounded-full shrink-0"
                        style={{ backgroundColor: slice.color }}
                      />
                      <span className="truncate text-[var(--mg-text-secondary)]">
                        {slice.label}
                      </span>
                    </div>
                    <span className="font-bold text-[var(--mg-text-primary)] mg-data">
                      {formatPercent(slice.weight, 1)}
                    </span>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>

        <div className="mg-card">
          <div className="flex items-center justify-between mb-3">
            <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">{t("holdings")}</h3>
            <span className="text-[10px] font-semibold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("records", { count: holdings.length })}
            </span>
          </div>

          {positionsQuery.isLoading ? (
            <div className="h-24 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
          ) : holdings.length === 0 ? (
            <p className="text-sm text-[var(--mg-text-muted)] py-10 text-center">
              {portfolioId ? t("noPositions") : t("selectFundPortfolioHint")}
            </p>
          ) : (
            <div className="overflow-x-auto rounded-xl border border-[var(--mg-border)]">
              <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                <thead className="bg-[var(--mg-surface-hover)]">
                  <tr>
                    <th className="px-4 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("symbol")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("qty")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("avgCost")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("lastPrice")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("marketValue")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("weight")}
                    </th>
                    <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                      {t("unrealized")}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                  {holdings.map((row) => (
                    <tr
                      key={row.symbol}
                      className="hover:bg-[var(--mg-surface-hover)] transition-colors"
                    >
                      <td className="px-4 py-3 text-xs font-bold text-[var(--mg-text-primary)]">
                        <div className="flex items-center gap-3">
                          <div className="flex h-7 w-7 items-center justify-center rounded bg-[var(--mg-bg-subtle)] shrink-0">
                            {row.assetClass === "RealEstate" ? (
                              <Building className="w-3.5 h-3.5 text-purple-400" />
                            ) : row.assetClass === "Stock" ? (
                              <BarChart3 className="w-3.5 h-3.5 text-blue-400" />
                            ) : row.assetClass === "Bond" ? (
                              <Landmark className="w-3.5 h-3.5 text-amber-400" />
                            ) : row.assetClass === "Cash" ? (
                              <Wallet className="w-3.5 h-3.5 text-emerald-400" />
                            ) : row.assetClass === "ETF" ? (
                              <Layers className="w-3.5 h-3.5 text-cyan-400" />
                            ) : (
                              <HelpCircle className="w-3.5 h-3.5 text-gray-400" />
                            )}
                          </div>
                          <div>
                            <div className="flex items-center gap-2">
                              <span>{row.symbol}</span>
                              {row.isStale && (
                                <span className="text-[9px] font-semibold uppercase tracking-widest text-amber-400">
                                  {t("stale")}
                                </span>
                              )}
                            </div>
                            <div className="text-[9px] text-[var(--mg-text-muted)] font-normal uppercase tracking-wider">
                              {row.assetClass}
                            </div>
                          </div>
                        </div>
                      </td>
                      <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                        {row.quantity.toLocaleString()}
                      </td>
                      <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                        {row.avgCost != null
                          ? row.avgCost.toLocaleString(undefined, {
                              maximumFractionDigits: 6,
                            })
                          : "—"}
                      </td>
                      <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                        {row.lastPrice != null
                          ? row.lastPrice.toLocaleString(undefined, {
                              maximumFractionDigits: 6,
                            })
                          : "—"}
                      </td>
                      <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                        {selectedFund
                          ? formatCurrency(
                              row.marketValue,
                              selectedFund.currency,
                            )
                          : row.marketValue.toLocaleString()}
                      </td>
                      <td className="px-4 py-3 text-right text-xs font-bold text-cyan-300 mg-data">
                        {formatPercent(row.weight)}
                      </td>
                      <td
                        className={`px-4 py-3 text-right text-xs font-bold mg-data ${row.unrealizedPnL == null ? "text-[var(--mg-text-muted)]" : row.unrealizedPnL >= 0 ? "text-emerald-400" : "text-rose-400"}`}
                      >
                        {row.unrealizedPnL == null
                          ? "—"
                          : selectedFund
                            ? formatCurrency(
                                row.unrealizedPnL,
                                selectedFund.currency,
                              )
                            : row.unrealizedPnL.toLocaleString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          <p className="mt-3 text-[10px] text-[var(--mg-text-muted)]">
            {valuation?.usedStaleQuotes
              ? t("staleQuotesWarning", {
                  seconds: valuation.maxQuoteAgeSeconds,
                })
              : t("valuationUsesLiveQuotes")}
          </p>
        </div>
      </div>

      <p className="text-[10px] text-[var(--mg-text-muted)]">
        {t("asOfNow", { time: new Date().toLocaleString() })}
      </p>

      {selectedFund ? (
        <FundRagPanel
          fundId={selectedFund.fundId}
          fundName={selectedFund.name}
          queryContext={ragContext}
        />
      ) : null}
    </section>
  );
}
