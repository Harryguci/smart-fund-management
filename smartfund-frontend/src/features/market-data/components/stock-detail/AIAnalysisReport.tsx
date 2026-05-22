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
} from "@/lib/api/predictive-analytics";
import { downloadBlob } from "@/lib/export-utils";
import {
  RobotOutlined,
  ThunderboltOutlined,
  InfoCircleOutlined,
  DownloadOutlined,
  ReloadOutlined,
} from "@ant-design/icons";
import { Skeleton, Empty, Badge, Button, Tooltip, message } from "antd";

interface AIAnalysisReportProps {
  symbol: string;
  isAdmin?: boolean;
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
  const [downloading, setDownloading] = React.useState(false);

  const handleRegenerate = async () => {
    if (!session?.accessToken) return;
    setRegenerating(true);
    try {
      const result = await triggerAnalysisReport(
        { symbols: [symbol], force_regenerate: true },
        session.accessToken,
      );
      if (result.completed > 0) {
        message.success(`Report regenerated for ${symbol}`);
        refetch();
      } else if (result.failed > 0) {
        message.error(`Failed to regenerate report for ${symbol}`);
      } else {
        message.info(`Report generation skipped for ${symbol}`);
      }
    } catch (err) {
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

  if (isLoading) {
    return (
      <div className="mg-card p-6">
        <div className="flex items-center gap-2 mb-4">
          <RobotOutlined className="text-[var(--mg-accent-start)] text-xl animate-pulse" />
          <h3 className="text-base font-bold text-[var(--mg-text-primary)]">
            AI Market Analysis
          </h3>
        </div>
        <Skeleton active paragraph={{ rows: 6 }} />
      </div>
    );
  }

  if (error || !data) {
    return (
      <div className="mg-card p-6 flex flex-col items-center justify-center min-h-[200px]">
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description={
            <span className="text-[var(--mg-text-muted)] text-sm">
              AI analysis is not yet available for {symbol}. Reports are
              generated on a schedule.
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
            Generate Now
          </Button>
        )}
      </div>
    );
  }

  const sentimentScore = data.metadata?.sentiment_score as number | undefined;
  const rsiValue = data.metadata?.rsi as number | undefined;

  return (
    <div className="mg-card p-6 space-y-6 relative overflow-hidden group">
      {/* Decorative background glow */}
      <div className="absolute -top-24 -right-24 w-48 h-48 bg-[var(--mg-accent-glow)] rounded-full blur-[80px] opacity-20 pointer-events-none group-hover:opacity-30 transition-opacity" />

      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-glow)] flex items-center justify-center border border-[var(--mg-accent-start)]/20 shadow-lg">
            <RobotOutlined className="text-[var(--mg-accent-start)] text-xl" />
          </div>
          <div>
            <h3 className="text-base font-bold text-[var(--mg-text-primary)] leading-none mb-1">
              SmartFund AI Agent
            </h3>
            <div className="flex items-center gap-2">
              <Badge
                status={data.status === "completed" ? "success" : "default"}
              />
              <span className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-widest font-bold">
                {data.status === "completed"
                  ? "Scheduled Report"
                  : data.status || "Report"}
              </span>
            </div>
          </div>
        </div>

        <div className="flex items-center gap-2">
          {isAdmin && (
            <Tooltip title="Regenerate report">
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
              Last Analysis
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

      <div className="mg-divider !my-0 opacity-10" />

      {/* Main Narrative Content — rendered as Markdown */}
      <div className="prose prose-sm max-w-none prose-headings:text-[var(--mg-text-primary)] prose-p:text-[var(--mg-text-secondary)] prose-strong:text-[var(--mg-text-primary)] prose-li:text-[var(--mg-text-secondary)] prose-a:text-[var(--mg-accent-start)] prose-code:bg-[var(--mg-bg-subtle)] prose-code:px-1 prose-code:rounded prose-code:text-xs selection:bg-[var(--mg-accent-glow)]">
        <ReactMarkdown remarkPlugins={[remarkGfm]}>
          {data.content}
        </ReactMarkdown>
      </div>

      {/* Footer / Meta Info */}
      <div className="flex items-center gap-4 pt-4 mt-6 border-t border-[var(--mg-border-ghost)]">
        {sentimentScore != null && (
          <div className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)]">
            <ThunderboltOutlined className="text-[var(--mg-warning)] text-xs" />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              Sentiment: {sentimentScore.toFixed(2)}
            </span>
          </div>
        )}
        {rsiValue != null && (
          <div className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)]">
            <InfoCircleOutlined className="text-[var(--mg-info)] text-xs" />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              Signals: {rsiValue.toFixed(1)} RSI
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
              {downloading ? "Downloading..." : "Download DOCX"}
            </span>
          </button>
        )}
      </div>
    </div>
  );
}
