"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { usePriceForecast } from "../../queries/use-price-forecast";
import { ForecastHorizonSelector } from "./ForecastHorizonSelector";
import { type ForecastHorizonTier } from "../../constants/forecast-horizons";
import { type PriceForecastResponse } from "@/lib/api/predictive-analytics";
import {
  RobotOutlined,
  ThunderboltOutlined,
  DownloadOutlined,
  ReloadOutlined,
  LoadingOutlined,
} from "@ant-design/icons";
import { Badge, Button, Tooltip, message } from "antd";
import { PriceForecastChart } from "../../../ai-intelligence/components/price-forecast-chart";

interface ForecastInsightPanelProps {
  symbol: string;
}

const MODEL_BADGES: Record<
  string,
  { label: string; icon: React.ReactNode; color: string }
> = {
  "transformer-tft": {
    label: "TFT (Deep Learning)",
    icon: <RobotOutlined />,
    color: "#7c3aed", // purple
  },
  sarima: {
    label: "SARIMA (Statistical)",
    icon: <ThunderboltOutlined />,
    color: "#0891b2", // cyan
  },
  boosting: {
    label: "Boosting (XGBoost / LightGBM)",
    icon: <RobotOutlined />,
    color: "#10b981", // emerald
  },
  statistical: {
    label: "Random Walk (Baseline)",
    icon: <ThunderboltOutlined />,
    color: "#64748b", // slate
  },
  fallback: {
    label: "No Data",
    icon: <ThunderboltOutlined />,
    color: "#ef4444", // red
  },
};

function getModelBadge(modelVersion: string) {
  for (const [key, badge] of Object.entries(MODEL_BADGES)) {
    if (modelVersion.startsWith(key)) return badge;
  }
  return {
    label: modelVersion || "Unknown",
    icon: <ThunderboltOutlined />,
    color: "#64748b",
  };
}

function generateSummaryMessage(
  forecast: PriceForecastResponse | null,
): string {
  if (!forecast || !forecast.points || forecast.points.length === 0) {
    return "No forecast data available.";
  }

  const current = forecast.current_price;
  const last = forecast.points[forecast.points.length - 1].predicted_price;
  const change = last - current;
  const changePct = current > 0 ? ((change / current) * 100).toFixed(1) : "0.0";
  const direction = change >= 0 ? "upward" : "downward";
  const days = forecast.horizon_days;
  const modelName = forecast.model_version;

  const firstCi = forecast.points[forecast.points.length - 1];
  const ciLower = firstCi.confidence_lower;
  const ciUpper = firstCi.confidence_upper;

  let summary = `${modelName} projects ${direction} movement from ${current.toFixed(2)} to ${last.toFixed(2)}`;
  summary += ` (${change >= 0 ? "+" : ""}${changePct}%) over ${days} days.`;

  if (ciLower != null && ciUpper != null) {
    summary += ` 95% CI: [${ciLower.toFixed(2)}, ${ciUpper.toFixed(2)}].`;
  }

  return summary;
}

function generateCsvFromForecast(forecast: PriceForecastResponse): string {
  const headers = [
    "timestamp",
    "predicted_price",
    "confidence_lower",
    "confidence_upper",
    "model_version",
    "current_price",
  ];
  const rows: string[] = [headers.join(",")];

  for (const point of forecast.points) {
    rows.push(
      [
        point.timestamp,
        point.predicted_price,
        point.confidence_lower ?? "",
        point.confidence_upper ?? "",
        forecast.model_version,
        forecast.current_price,
      ].join(","),
    );
  }

  return rows.join("\n");
}

async function handleExportCsv(
  symbol: string,
  forecast: PriceForecastResponse,
  horizonDays: number,
  modelType: string | undefined,
) {
  try {
    const csv = generateCsvFromForecast(forecast);
    const blob = new Blob([csv], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = `${symbol}_forecast_${modelType || "auto"}_${horizonDays}d.csv`;
    link.click();
    URL.revokeObjectURL(url);
    message.success("CSV exported successfully");
  } catch {
    message.error("Failed to export CSV");
  }
}

export function ForecastInsightPanel({ symbol }: ForecastInsightPanelProps) {
  const t = useTranslations("AdminMarket");

  const [selectedModel, setSelectedModel] = React.useState<string | undefined>(
    undefined,
  );
  const [selectedTier, setSelectedTier] = React.useState<ForecastHorizonTier>("medium");
  const [exporting, setExporting] = React.useState(false);

  const {
    data: forecast,
    isLoading,
    error,
    refetch,
  } = usePriceForecast(symbol, {
    horizonTier: selectedTier,
    modelType: selectedModel,
  });

  const badge = forecast ? getModelBadge(forecast.model_version) : null;
  const summary = generateSummaryMessage(forecast ?? null);

  if (isLoading) {
    return (
      <div className="mg-card p-4">
        <div className="flex items-center gap-2">
          <LoadingOutlined className="text-[var(--mg-accent-start)]" />
          <span className="text-sm text-[var(--mg-text-muted)]">
            Loading forecast...
          </span>
        </div>
      </div>
    );
  }

  if (error || !forecast) {
    return (
      <div className="mg-card p-4">
        <div className="flex items-center justify-between">
          <span className="text-sm text-[var(--mg-text-muted)]">
            {t("forecastUnavailable", { defaultValue: "Forecast unavailable" })}
          </span>
          <Button
            size="small"
            icon={<ReloadOutlined />}
            onClick={() => refetch()}
            type="text"
          >
            Retry
          </Button>
        </div>
      </div>
    );
  }

  return (
    <div className="mg-card p-5 space-y-4 relative overflow-hidden">
      {/* Decorative glow */}
      <div className="absolute -top-12 -right-12 w-32 h-32 bg-[var(--mg-accent-glow)] rounded-full blur-[60px] opacity-15 pointer-events-none" />

      {/* Header: Model badge + actions */}
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <ForecastHorizonSelector value={selectedTier} onChange={setSelectedTier} />
        <div className="flex items-center gap-3 ml-auto">
          <div
            className="w-9 h-9 rounded-lg flex items-center justify-center border"
            style={{
              backgroundColor: `${badge?.color || "#64748b"}15`,
              borderColor: `${badge?.color || "#64748b"}30`,
            }}
          >
            <span style={{ color: badge?.color, fontSize: "14px" }}>
              {badge?.icon}
            </span>
          </div>
          <div>
            <p className="text-xs font-bold text-[var(--mg-text-primary)] leading-tight">
              {t("priceForecast", { defaultValue: "Price Forecast" })}
            </p>
            <Badge
              count={
                <span
                  className="text-[10px] font-bold px-1.5 py-0.5 rounded-full"
                  style={{
                    backgroundColor: `${badge?.color || "#64748b"}20`,
                    color: badge?.color || "#64748b",
                  }}
                >
                  {badge?.label}
                </span>
              }
              offset={[0, 0]}
            />
          </div>
        </div>

        <div className="flex items-center gap-2">
          {/* Model selector */}
          <Tooltip title="Choose forecast model">
            <select
              value={selectedModel ?? ""}
              onChange={(e) => setSelectedModel(e.target.value || undefined)}
              className="text-[10px] font-bold bg-[var(--mg-bg-elevated)] border border-[var(--mg-border)] rounded-md px-2 py-1 text-[var(--mg-text-secondary)] cursor-pointer outline-none"
            >
              <option value="">Auto (best)</option>
              <option value="boosting">Boosting</option>
              <option value="sarima">SARIMA</option>
              <option value="statistical">Statistical</option>
              <option value="transformer-tft">TFT (DL)</option>
            </select>
          </Tooltip>

          {/* Export CSV */}
          <Tooltip title="Export as CSV">
            <Button
              size="small"
              type="text"
              icon={<DownloadOutlined />}
              loading={exporting}
              onClick={async () => {
                if (!forecast) return;
                setExporting(true);
                await handleExportCsv(
                  symbol,
                  forecast,
                  forecast.horizon_days ?? 30,
                  selectedModel,
                );
                setExporting(false);
              }}
            />
          </Tooltip>
        </div>
      </div>

      {/* Summary message */}
      <div className="bg-[var(--mg-bg-subtle)] rounded-lg p-3 border border-[var(--mg-border)]">
        <p className="text-xs text-[var(--mg-text-secondary)] leading-relaxed">
          {summary}
        </p>
      </div>

      {/* Chart view */}
      <div className="bg-[var(--mg-bg-subtle)] rounded-lg p-3 border border-[var(--mg-border)] space-y-3">
        <div className="flex items-center justify-between gap-3">
          <div>
            <p className="text-xs font-bold text-[var(--mg-text-primary)]">
              Forecast Graph
            </p>
            <p className="text-[10px] text-[var(--mg-text-muted)]">
              Backend chart data is rendered here when available.
            </p>
          </div>
          {forecast.chart_paths?.length ? (
            <span className="text-[10px] font-bold px-2 py-1 rounded-full bg-emerald-500/15 text-emerald-300 border border-emerald-500/20">
              {forecast.chart_paths.length} chart file
              {forecast.chart_paths.length > 1 ? "s" : ""}
            </span>
          ) : null}
        </div>

        <div className="min-h-[260px]">
          {forecast.chart_path &&
          /^(https?:)?\/\//i.test(forecast.chart_path) ? (
            // The backend may return a direct chart URL; render it as-is when available.
            // eslint-disable-next-line @next/next/no-img-element
            <img
              src={forecast.chart_path}
              alt={`${symbol} forecast chart`}
              className="w-full h-auto rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]"
            />
          ) : (
            <PriceForecastChart data={forecast} height={280} />
          )}
        </div>
      </div>

      {/* Model info footer */}
      {forecast && (
        <div className="flex items-center gap-4 text-[10px] text-[var(--mg-text-muted)]">
          <span>
            Model:{" "}
            <strong className="text-[var(--mg-text-secondary)]">
              {forecast.model_version}
            </strong>
          </span>
          <span>
            Confidence:{" "}
            <strong className="text-[var(--mg-text-secondary)]">
              {(forecast.confidence_level * 100).toFixed(0)}%
            </strong>
          </span>
          <span>
            Generated:{" "}
            <strong className="text-[var(--mg-text-secondary)]">
              {new Date(forecast.generated_at).toLocaleString()}
            </strong>
          </span>
        </div>
      )}
    </div>
  );
}
