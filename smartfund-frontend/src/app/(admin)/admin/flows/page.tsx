"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useFundFlows } from "@/features/admin-ops/queries/use-fund-flows";
import { useFlowsForecast, useLiquidityAlerts } from "@/features/admin-ops/queries/use-flows-forecast";
import { AiLabel } from "@/features/admin-ops/components/ai-label";
import { FlowsForecastChart } from "@/features/admin-ops/components/flows-forecast-chart";
import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";
import { MarketPricePulse } from "@/features/market-data/components/market-price-pulse";
import { Calendar, Search, TrendingUp, AlertTriangle } from "lucide-react";

export default function AdminFlowsPage() {
  const t = useTranslations("AdminFlows");
  const [fromDate, setFromDate] = React.useState<string | undefined>();
  const [toDate, setToDate] = React.useState<string | undefined>();
  const [fundId, setFundId] = React.useState<string | undefined>();

  const flowsQuery = useFundFlows({ fromDate, toDate, fundId });
  const forecastQuery = useFlowsForecast({ fundId, horizonDays: 30 });
  const alertsQuery = useLiquidityAlerts({ fundId });

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="mg-heading-lg tracking-tight">{t("title")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <div className="flex flex-wrap items-center gap-6 bg-[var(--mg-bg-subtle)] p-5 rounded-2xl border border-[var(--mg-border-ghost)]">
        <div className="flex items-center gap-4 flex-1 min-w-[300px]">
          <div className="flex flex-col gap-1.5 flex-1">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Calendar className="w-3 h-3" /> {t("duration")}
            </label>
            <div className="flex items-center gap-2">
              <input
                type="date"
                className="h-10 flex-1 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={fromDate ?? ""}
                onChange={(e) => setFromDate(e.target.value || undefined)}
              />
              <span className="text-[var(--mg-text-muted)]">—</span>
              <input
                type="date"
                className="h-10 flex-1 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={toDate ?? ""}
                onChange={(e) => setToDate(e.target.value || undefined)}
              />
            </div>
          </div>
          <div className="flex flex-col gap-1.5 min-w-[200px] flex-1">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Search className="w-3 h-3" /> {t("targetFund")}
            </label>
            <input
              type="text"
              placeholder={t("fundIdOptional")}
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={fundId ?? ""}
              onChange={(e) => setFundId(e.target.value || undefined)}
            />
          </div>
        </div>
      </div>

      <div className="grid gap-6 lg:grid-cols-[1fr_400px]">
        <div className="mg-card p-0 overflow-hidden flex flex-col h-fit">
          <div className="bg-[var(--mg-bg-subtle)] px-6 py-3 border-b border-[var(--mg-border-ghost)] flex items-center justify-between">
            <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">{t("txHistory")}</span>
          </div>
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
              <thead className="bg-[var(--mg-bg-subtle)]">
                <tr>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colDate")}</th>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colPortfolio")}</th>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colType")}</th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colNetAmount")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                {flowsQuery.isLoading ? (
                  <tr>
                    <td colSpan={4} className="px-6 py-20 text-center">
                      <div className="w-8 h-8 mx-auto rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin mb-3" />
                      <span className="text-xs text-[var(--mg-text-muted)] font-bold uppercase tracking-widest">{t("processing")}</span>
                    </td>
                  </tr>
                ) : flowsQuery.data?.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium">
                      {t("noFlows")}
                    </td>
                  </tr>
                ) : (
                  flowsQuery.data?.map((flow) => (
                    <tr key={flow.id} className="hover:bg-[var(--mg-surface-hover)] transition-colors group">
                      <td className="px-6 py-5 whitespace-nowrap text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                        {new Date(flow.createdAt).toLocaleDateString()}
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        <div className="flex flex-col">
                          <span className="text-sm font-bold text-[var(--mg-text-primary)] group-hover:text-[var(--mg-accent-start)] transition-colors">{flow.fundName}</span>
                          <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase mt-0.5">{flow.fundId}</span>
                        </div>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        <span
                          className={`mg-badge ${
                            flow.type === "subscription"
                              ? "mg-badge-success"
                              : "bg-orange-500/10 text-orange-400 border border-orange-500/20"
                          }`}
                        >
                          {flow.type}
                        </span>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap text-right">
                        <span
                          className={`text-sm font-bold mg-data drop-shadow-[0_0_8px_rgba(255,255,255,0.1)] ${
                            flow.type === "subscription" ? "text-[var(--mg-success)]" : "text-orange-400"
                          }`}
                        >
                          {flow.type === "redemption" ? "-" : "+"}
                          {flow.amount.toLocaleString(undefined, {
                            style: "currency",
                            currency: flow.currency,
                            maximumFractionDigits: 0,
                          })}
                        </span>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>

        <div className="space-y-6">
          <div className="mg-card bg-gradient-to-br from-[var(--mg-accent-start)]/[0.03] to-transparent">
            <div className="flex items-center justify-between mb-6">
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl bg-[var(--mg-accent-start)]/10 flex items-center justify-center text-[var(--mg-accent-start)]">
                  <TrendingUp className="w-5 h-5" />
                </div>
                <h3 className="text-base font-bold text-[var(--mg-text-primary)] tracking-tight">{t("aiForecast")}</h3>
              </div>
              <AiLabel />
            </div>
            <div className="min-h-[220px]">
              {!fundId && <p className="text-center py-20 text-xs text-[var(--mg-text-muted)] font-medium">{t("selectFundForecast")}</p>}
              {fundId && forecastQuery.isLoading && <div className="h-[200px] w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />}
              {fundId && forecastQuery.data && (
                <div className="bg-[var(--mg-bg-subtle)] p-2 rounded-2xl border border-[var(--mg-border-ghost)]">
                  <FlowsForecastChart data={forecastQuery.data} height={200} />
                </div>
              )}
            </div>
          </div>

          <div className="mg-card">
            <div className="flex items-center justify-between mb-6">
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl bg-amber-500/10 flex items-center justify-center text-amber-500">
                  <AlertTriangle className="w-5 h-5" />
                </div>
                <h3 className="text-base font-bold text-[var(--mg-text-primary)] tracking-tight">{t("intelligenceAlerts")}</h3>
              </div>
              <AiLabel />
            </div>
            <div className="space-y-4">
              {!fundId && <p className="text-center py-10 text-xs text-[var(--mg-text-muted)] font-medium italic">{t("liquidityInactive")}</p>}
              {fundId && alertsQuery.data?.alerts.length === 0 && (
                <p className="text-center py-6 text-xs text-[var(--mg-success)] font-medium bg-[var(--mg-success)]/5 rounded-xl border border-[var(--mg-border-ghost)]">
                  {t("noLiquidityThreats")}
                </p>
              )}
              {fundId &&
                alertsQuery.data?.alerts.map((alert) => (
                  <div key={alert.id} className="p-4 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] hover:border-amber-500/30 transition-colors cursor-default">
                    <p className="text-[9px] font-black uppercase tracking-[0.2em] text-amber-500 mb-1.5">{alert.level}</p>
                    <p className="text-sm font-bold text-[var(--mg-text-primary)] mb-1.5">{alert.title}</p>
                    <p className="text-xs text-[var(--mg-text-secondary)] leading-relaxed">{alert.description}</p>
                  </div>
                ))}
            </div>
          </div>

          <MarketPricePulse symbols={[fundId ?? "AAPL"]} />
        </div>
      </div>
    </section>
  );
}
