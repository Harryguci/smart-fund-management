"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Select } from "antd";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useFlowsForecast, useLiquidityAlerts } from "@/features/admin-ops/queries/use-flows-forecast";
import { FlowsForecastChart } from "@/features/admin-ops/components/flows-forecast-chart";
import { AiLabel } from "@/features/admin-ops/components/ai-label";
import { RecommendationSettingsPanel } from "@/features/admin-ops/components/recommendation-settings-panel";
import { BrainCircuit, TrendingUp, AlertTriangle, Search } from "lucide-react";

export default function AdminAiForecastPage() {
  const t = useTranslations("AdminAiForecast");
  const fundsQuery = useFundsSummary();
  const [fundId, setFundId] = React.useState<string | null>(null);

  React.useEffect(() => {
    if (!fundId && fundsQuery.data && fundsQuery.data.length > 0) {
      setFundId(fundsQuery.data[0].fundId);
    }
  }, [fundId, fundsQuery.data]);

  const forecastQuery = useFlowsForecast({ fundId: fundId ?? undefined, horizonDays: 30 });
  const alertsQuery = useLiquidityAlerts({ fundId: fundId ?? undefined });

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="mg-heading-lg tracking-tight">
          {t("title") || "Flow Forecast"}
        </h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {t("subtitle") ||
            "AI-powered cash flow forecasting and liquidity intelligence. Predict subscription and redemption patterns using machine learning."}
        </p>
      </div>

      <div className="mg-card space-y-4">
        <div className="flex items-center gap-3">
          <div className="w-9 h-9 rounded-xl bg-[var(--mg-accent-start)]/10 flex items-center justify-center text-[var(--mg-accent-start)]">
            <Search className="w-5 h-5" />
          </div>
          <div className="flex-1 min-w-0">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest block mb-1.5">
              {t("selectFund") || "Select Fund"}
            </label>
            <div className="sf-antd-select max-w-sm">
              <Select
                className="w-full"
                showSearch
                placeholder={
                  fundsQuery.isLoading
                    ? t("loadingFunds") || "Loading funds..."
                    : (t("selectFund") || "Select Fund")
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
        </div>
      </div>

      <div className="grid gap-6 lg:grid-cols-[1fr_400px]">
        <div className="mg-card bg-gradient-to-br from-[var(--mg-accent-start)]/[0.03] to-transparent">
          <div className="flex items-center justify-between mb-6">
            <div className="flex items-center gap-3">
              <div className="w-9 h-9 rounded-xl bg-[var(--mg-accent-start)]/10 flex items-center justify-center text-[var(--mg-accent-start)]">
                <TrendingUp className="w-5 h-5" />
              </div>
              <h3 className="text-base font-bold text-[var(--mg-text-primary)] tracking-tight">
                {t("aiForecast") || "AI Cash Flow Forecast"}
              </h3>
            </div>
            <AiLabel />
          </div>
          <div className="min-h-[220px]">
            {!fundId && (
              <p className="text-center py-20 text-xs text-[var(--mg-text-muted)] font-medium">
                {t("selectFundForecast") || "Select a fund to view the forecast"}
              </p>
            )}
            {fundId && forecastQuery.isLoading && (
              <div className="h-[200px] w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
            )}
            {fundId && forecastQuery.data && (
              <div className="bg-[var(--mg-bg-subtle)] p-2 rounded-2xl border border-[var(--mg-border-ghost)]">
                <FlowsForecastChart data={forecastQuery.data} height={220} />
              </div>
            )}
            {fundId && forecastQuery.isError && (
              <p className="text-center py-20 text-xs text-rose-400 font-medium">
                {t("forecastError") || "Failed to load forecast data."}
              </p>
            )}
          </div>
        </div>

        <div className="space-y-6">
          <div className="mg-card">
            <div className="flex items-center justify-between mb-6">
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl bg-amber-500/10 flex items-center justify-center text-amber-500">
                  <AlertTriangle className="w-5 h-5" />
                </div>
                <h3 className="text-base font-bold text-[var(--mg-text-primary)] tracking-tight">
                  {t("intelligenceAlerts") || "Liquidity Intelligence"}
                </h3>
              </div>
              <AiLabel />
            </div>
            <div className="space-y-4">
              {!fundId && (
                <p className="text-center py-10 text-xs text-[var(--mg-text-muted)] font-medium italic">
                  {t("liquidityInactive") || "Select a fund to view liquidity alerts"}
                </p>
              )}
              {fundId && alertsQuery.isLoading && (
                <div className="h-24 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
              )}
              {fundId && alertsQuery.data?.alerts.length === 0 && (
                <p className="text-center py-6 text-xs text-[var(--mg-success)] font-medium bg-[var(--mg-success)]/5 rounded-xl border border-[var(--mg-border-ghost)]">
                  {t("noLiquidityThreats") || "No liquidity threats detected"}
                </p>
              )}
              {fundId && alertsQuery.isError && (
                <p className="text-center py-6 text-xs text-rose-400 font-medium">
                  {t("alertsError") || "Failed to load liquidity alerts."}
                </p>
              )}
              {fundId &&
                alertsQuery.data?.alerts.map((alert) => (
                  <div
                    key={alert.id}
                    className="p-4 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] hover:border-amber-500/30 transition-colors cursor-default"
                  >
                    <p className="text-[9px] font-black uppercase tracking-[0.2em] text-amber-500 mb-1.5">
                      {alert.level}
                    </p>
                    <p className="text-sm font-bold text-[var(--mg-text-primary)] mb-1.5">{alert.title}</p>
                    <p className="text-xs text-[var(--mg-text-secondary)] leading-relaxed">
                      {alert.description}
                    </p>
                  </div>
                ))}
            </div>
          </div>

          <div className="mg-card">
            <div className="flex items-center gap-3">
              <div className="w-9 h-9 rounded-xl bg-blue-500/10 flex items-center justify-center text-blue-400">
                <BrainCircuit className="w-5 h-5" />
              </div>
              <div>
                <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                  {t("modelInfo") || "Forecast Model"}
                </h3>
                <p className="text-[10px] text-[var(--mg-text-muted)]">
                  {t("modelDescription") ||
                    "30-day cash flow projection using ensemble of time-series models with seasonal decomposition."}
                </p>
              </div>
            </div>
          </div>
        </div>
      </div>

      <RecommendationSettingsPanel />
    </section>
  );
}
