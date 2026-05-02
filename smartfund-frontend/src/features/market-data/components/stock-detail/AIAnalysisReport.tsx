"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useAnalysisReport } from "../../queries/use-analysis-report";
import { RobotOutlined, ThunderboltOutlined, InfoCircleOutlined } from "@ant-design/icons";
import { Skeleton, Empty, Badge } from "antd";

interface AIAnalysisReportProps {
  symbol: string;
}

export function AIAnalysisReport({ symbol }: AIAnalysisReportProps) {
  const t = useTranslations("MarketData");
  const { data, isLoading, error } = useAnalysisReport(symbol);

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
              AI analysis is temporarily unavailable for {symbol}
            </span>
          }
        />
      </div>
    );
  }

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
              <Badge status="processing" color="var(--mg-success)" />
              <span className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-widest font-bold">
                Real-time Intelligence
              </span>
            </div>
          </div>
        </div>
        
        <div className="text-right">
          <span className="text-[10px] text-[var(--mg-text-muted)] block uppercase mb-1">Last Analysis</span>
          <span className="text-xs font-medium text-[var(--mg-text-secondary)]">
            {new Date(data.generated_at).toLocaleDateString()} {new Date(data.generated_at).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
          </span>
        </div>
      </div>

      <div className="mg-divider !my-0 opacity-10" />

      {/* Main Narrative Content */}
      <div className="prose prose-sm max-w-none">
        <div className="text-[var(--mg-text-secondary)] leading-relaxed whitespace-pre-wrap font-sans text-sm selection:bg-[var(--mg-accent-glow)]">
          {data.content}
        </div>
      </div>

      {/* Footer / Meta Info */}
      <div className="flex items-center gap-4 pt-4 mt-6 border-t border-[var(--mg-border-ghost)]">
        <div className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)]">
          <ThunderboltOutlined className="text-[var(--mg-warning)] text-xs" />
          <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
            Sentiment: {data.metadata?.sentiment_score?.toFixed(2) || "N/A"}
          </span>
        </div>
        <div className="flex items-center gap-1.5 px-3 py-1.5 bg-[var(--mg-bg-subtle)] rounded-lg border border-[var(--mg-border)]">
          <InfoCircleOutlined className="text-[var(--mg-info)] text-xs" />
          <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
            Signals: {data.metadata?.rsi?.toFixed(1) || "N/A"} RSI
          </span>
        </div>
      </div>
    </div>
  );
}
