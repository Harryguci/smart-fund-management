"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { useQueryClient } from "@tanstack/react-query";
import { useAnalysisReport } from "../../queries/use-analysis-report";
import {
  downloadAnalysisReportDocx,
  triggerAnalysisReport,
  type AnalysisReportMetadata,
  type ForecastHorizonTier,
  type HorizonSummaryRow,
} from "@/lib/api/predictive-analytics";
import { downloadBlob } from "@/lib/export-utils";
import { PriceForecastChart } from "@/features/ai-intelligence/components/price-forecast-chart";
import { FORECAST_HORIZON_TIERS } from "../../constants/forecast-horizons";
import {
  RobotOutlined,
  ThunderboltOutlined,
  InfoCircleOutlined,
  DownloadOutlined,
  ReloadOutlined,
} from "@ant-design/icons";
import { Skeleton, Empty, Badge, Button, Tooltip, message, Tabs, Table } from "antd";

interface AIAnalysisReportProps {
  symbol: string;
  isAdmin?: boolean;
}

function formatPct(value?: number | null): string {
  if (value == null || Number.isNaN(value)) return "—";
  const sign = value >= 0 ? "+" : "";
  return `${sign}${value.toFixed(2)}%`;
}

function formatMoney(value?: number | null): string {
  if (value == null || Number.isNaN(value)) return "—";
  return value.toLocaleString(undefined, { maximumFractionDigits: 2 });
}

export function AIAnalysisReport({
  symbol,
  isAdmin = false,
}: AIAnalysisReportProps) {
  const t = useTranslations("MarketData");
  const { data: session } = useSession();
  const queryClient = useQueryClient();
  const { data, isLoading, error, refetch } = useAnalysisReport(symbol);
  const [regenerating, setRegenerating] = React.useState(false);
  const [pollingForReport, setPollingForReport] = React.useState(false);
  const [downloading, setDownloading] = React.useState(false);

  React.useEffect(() => {
    if (!pollingForReport) return;

    if (data?.status === "completed") {
      setPollingForReport(false);
      message.success(`Report generated for ${symbol}`);
      return;
    }

    const intervalId = window.setInterval(() => {
      void refetch();
    }, 15_000);

    return () => window.clearInterval(intervalId);
  }, [data?.status, pollingForReport, refetch, symbol]);

  const handleRegenerate = async () => {
    if (!session?.accessToken) return;
    setRegenerating(true);
    try {
      await triggerAnalysisReport(
        { symbols: [symbol], force_regenerate: true },
        session.accessToken,
      );
      setPollingForReport(true);
      message.info(`Report generation queued for ${symbol}. Polling for completion...`);
      void refetch();
    } catch {
      message.error("Failed to trigger report generation");
    } finally {
      setRegenerating(false);
    }
  };

  const handleDownloadDocx = async () => {
    if (!session?.accessToken || !data) {
      message.error("Authentication required to download the report");
      return;
    }
    const report = data;
    const filename = `${symbol}_PhanTichAI_${new Date(report.generated_at).toISOString().slice(0, 10)}.docx`;

    setDownloading(true);
    try {
      const blob = await downloadAnalysisReportDocx(symbol, session.accessToken);
      await downloadBlob(blob, filename);
      await queryClient.invalidateQueries({
        queryKey: ["ai-analysis-report", symbol],
      });
    } catch {
      message.error("Failed to download DOCX report");
    } finally {
      setDownloading(false);
    }
  };

  if (isLoading || (pollingForReport && !data)) {
    return (
      <div className="mg-card p-6">
        <div className="flex items-center gap-2 mb-4">
          <RobotOutlined className="text-[var(--mg-accent-start)] text-xl animate-pulse" />
          <h3 className="text-base font-bold text-[var(--mg-text-primary)]">
            {t("aiAnalysisTitle")}
          </h3>
        </div>
        <p className="mb-3 text-xs uppercase tracking-widest text-[var(--mg-text-muted)]">
          {pollingForReport
            ? `Generating report for ${symbol}. This can take up to 30 minutes.`
            : t("aiAnalysisTitle")}
        </p>
        <Skeleton active paragraph={{ rows: 6 }} />
      </div>
    );
  }

  if (error) {
    return (
      <div className="mg-card p-6 flex flex-col items-center justify-center min-h-[200px]">
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description={
            <span className="text-[var(--mg-text-muted)] text-sm">
              {t("aiAnalysisUnavailable", { symbol })}
            </span>
          }
        />
        {isAdmin && session?.accessToken && (
          <Button
            type="primary"
            icon={<ReloadOutlined />}
            loading={regenerating}
            onClick={handleRegenerate}
            className="mt-4"
            size="small"
          >
            {t("generateNow")}
          </Button>
        )}
      </div>
    );
  }

  if (!data) {
    return (
      <div className="mg-card p-6 flex flex-col items-center justify-center min-h-[200px]">
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description={
            <span className="text-[var(--mg-text-muted)] text-sm">
              {t("aiAnalysisUnavailable", { symbol })}
            </span>
          }
        />
        {isAdmin && session?.accessToken && (
          <Button
            type="primary"
            icon={<ReloadOutlined />}
            loading={regenerating}
            onClick={handleRegenerate}
            className="mt-4"
            size="small"
          >
            {t("generateNow")}
          </Button>
        )}
      </div>
    );
  }

  const metadata = (data.metadata ?? {}) as AnalysisReportMetadata;
  const sentimentScore = metadata.sentiment_score;
  const rsiValue = metadata.rsi;
  const summaryRows = metadata.horizon_summary_table ?? [];
  const chartDataByTier = metadata.chart_data_by_tier ?? {};
  const chartPathsByTier = metadata.chart_paths_by_tier ?? {};
  const compareChartPath = metadata.compare_chart_path;

  const summaryColumns = [
    {
      title: t("horizonSummary.tier"),
      dataIndex: "tier",
      key: "tier",
      render: (tier: ForecastHorizonTier) => t(`horizonTier.${tier}`),
    },
    {
      title: t("horizonSummary.days"),
      dataIndex: "horizon_days",
      key: "horizon_days",
    },
    {
      title: t("horizonSummary.target"),
      dataIndex: "target_price",
      key: "target_price",
      render: (value: number | null) => formatMoney(value),
    },
    {
      title: t("horizonSummary.change"),
      dataIndex: "change_pct",
      key: "change_pct",
      render: (value: number | null) => formatPct(value),
    },
    {
      title: t("horizonSummary.confidence"),
      dataIndex: "confidence_level",
      key: "confidence_level",
      render: (value: number | null) =>
        value != null ? `${Math.round(value * 100)}%` : "—",
    },
    {
      title: t("horizonSummary.model"),
      dataIndex: "model_version",
      key: "model_version",
    },
  ];

  const tierTabItems: { key: string; label: React.ReactNode; children: React.ReactNode }[] =
    FORECAST_HORIZON_TIERS.map((tier) => {
    const chartData = chartDataByTier[tier];
    const chartPath = chartPathsByTier[tier];
    const tierMeta = metadata.forecasts_by_tier?.[tier];

    return {
      key: tier,
      label: t(`horizonTier.${tier}`),
      children: (
        <div className="space-y-4">
          {tierMeta && (
            <div className="grid grid-cols-2 md:grid-cols-4 gap-3 text-xs">
              <div className="rounded-lg border border-[var(--mg-border)] p-3">
                <div className="text-[10px] uppercase text-[var(--mg-text-muted)]">{t("horizonSummary.target")}</div>
                <div className="font-semibold text-[var(--mg-text-primary)]">{formatMoney(tierMeta.target_price)}</div>
              </div>
              <div className="rounded-lg border border-[var(--mg-border)] p-3">
                <div className="text-[10px] uppercase text-[var(--mg-text-muted)]">{t("horizonSummary.change")}</div>
                <div className="font-semibold text-[var(--mg-text-primary)]">{formatPct(tierMeta.change_pct)}</div>
              </div>
              <div className="rounded-lg border border-[var(--mg-border)] p-3">
                <div className="text-[10px] uppercase text-[var(--mg-text-muted)]">{t("horizonSummary.confidence")}</div>
                <div className="font-semibold text-[var(--mg-text-primary)]">
                  {tierMeta.confidence_level != null
                    ? `${Math.round(tierMeta.confidence_level * 100)}%`
                    : "—"}
                </div>
              </div>
              <div className="rounded-lg border border-[var(--mg-border)] p-3">
                <div className="text-[10px] uppercase text-[var(--mg-text-muted)]">{t("horizonSummary.model")}</div>
                <div className="font-semibold text-[var(--mg-text-primary)]">{tierMeta.model_version ?? "—"}</div>
              </div>
            </div>
          )}
          {chartData ? (
            <PriceForecastChart data={chartData as never} height={240} />
          ) : chartPath ? (
            // eslint-disable-next-line @next/next/no-img-element
            <img
              src={chartPath}
              alt={t("horizonChartAlt", { tier: t(`horizonTier.${tier}`) })}
              className="w-full rounded-lg border border-[var(--mg-border)]"
            />
          ) : (
            <p className="text-sm text-[var(--mg-text-muted)]">{t("noTierChart")}</p>
          )}
        </div>
      ),
    };
  });

  if (compareChartPath || metadata.compare_chart_data) {
    tierTabItems.push({
      key: "compare",
      label: t("compareHorizons"),
      children: compareChartPath ? (
        // eslint-disable-next-line @next/next/no-img-element
        <img
          src={compareChartPath}
          alt={t("compareChartAlt")}
          className="w-full rounded-lg border border-[var(--mg-border)]"
        />
      ) : metadata.compare_chart_data ? (
        <PriceForecastChart data={metadata.compare_chart_data as never} height={260} />
      ) : (
        <p className="text-sm text-[var(--mg-text-muted)]">{t("noTierChart")}</p>
      ),
    });
  }

  return (
    <div className="mg-card p-6 space-y-6 relative overflow-hidden group">
      <div className="absolute -top-24 -right-24 w-48 h-48 bg-[var(--mg-accent-glow)] rounded-full blur-[80px] opacity-20 pointer-events-none group-hover:opacity-30 transition-opacity" />

      <div className="flex items-center justify-between gap-4 flex-wrap">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-glow)] flex items-center justify-center border border-[var(--mg-accent-start)]/20 shadow-lg">
            <RobotOutlined className="text-[var(--mg-accent-start)] text-xl" />
          </div>
          <div>
            <h3 className="text-base font-bold text-[var(--mg-text-primary)] leading-none mb-1">
              SmartFund AI Agent
            </h3>
            <div className="flex items-center gap-2">
              <Badge status={data.status === "completed" ? "success" : "default"} />
              <span className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-widest font-bold">
                {data.status === "completed" ? t("reportGenerated") : data.status || "Report"}
              </span>
            </div>
          </div>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          {isAdmin && (
            <Tooltip title={t("regenerate")}>
              <Button
                type="text"
                icon={<ReloadOutlined />}
                loading={regenerating}
                onClick={handleRegenerate}
                size="small"
              />
            </Tooltip>
          )}
          <div className="text-right">
            <span className="text-[10px] text-[var(--mg-text-muted)] block uppercase mb-1">
              {t("lastAnalysis")}
            </span>
            <span className="text-xs font-medium text-[var(--mg-text-secondary)]">
              {new Date(data.generated_at).toLocaleDateString()}{" "}
              {new Date(data.generated_at).toLocaleTimeString([], {
                hour: "2-digit",
                minute: "2-digit",
              })}
            </span>
          </div>
        </div>
      </div>

      {summaryRows.length > 0 && (
        <div className="space-y-2">
          <h4 className="text-xs font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            {t("horizonSummary.title")}
          </h4>
          <Table<HorizonSummaryRow>
            size="small"
            pagination={false}
            rowKey="tier"
            columns={summaryColumns}
            dataSource={summaryRows}
            scroll={{ x: true }}
          />
        </div>
      )}

      <div className="mg-divider !my-0 opacity-10" />

      <div className="prose prose-sm max-w-none prose-headings:text-[var(--mg-text-primary)] prose-p:text-[var(--mg-text-secondary)] prose-strong:text-[var(--mg-text-primary)] prose-li:text-[var(--mg-text-secondary)] prose-a:text-[var(--mg-accent-start)] prose-code:bg-[var(--mg-bg-subtle)] prose-code:px-1 prose-code:rounded prose-code:text-xs selection:bg-[var(--mg-accent-glow)]">
        <ReactMarkdown remarkPlugins={[remarkGfm]}>{data.content}</ReactMarkdown>
      </div>

      {(Object.keys(chartDataByTier).length > 0 ||
        Object.keys(chartPathsByTier).length > 0 ||
        compareChartPath ||
        metadata.compare_chart_data) && (
        <div className="space-y-3">
          <h4 className="text-xs font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
            {t("horizonChartsTitle")}
          </h4>
          <Tabs
            defaultActiveKey="medium"
            items={tierTabItems}
          />
        </div>
      )}

      <div className="flex items-center gap-4 pt-4 mt-6 border-t border-[var(--mg-border-ghost)] flex-wrap">
        {sentimentScore != null && (
          <div className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)]">
            <ThunderboltOutlined className="text-[var(--mg-warning)] text-xs" />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              {t("sentiment")}: {sentimentScore.toFixed(2)}
            </span>
          </div>
        )}
        {rsiValue != null && (
          <div className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)]">
            <InfoCircleOutlined className="text-[var(--mg-info)] text-xs" />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              {t("signals")}: {rsiValue.toFixed(1)} RSI
            </span>
          </div>
        )}
        {data.file_path && (
          <button
            type="button"
            onClick={handleDownloadDocx}
            className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-accent-start)] transition-colors ml-auto"
            disabled={downloading}
          >
            <DownloadOutlined className="text-[var(--mg-accent-start)] text-xs" />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              {downloading ? "Downloading..." : t("downloadDocx")}
            </span>
          </button>
        )}
      </div>
    </div>
  );
}
