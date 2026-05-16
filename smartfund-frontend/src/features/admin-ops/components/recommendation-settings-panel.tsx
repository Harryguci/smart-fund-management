"use client";

import * as React from "react";
import { BrainCircuit, Clock3, Save, SendHorizonal } from "lucide-react";
import {
  useQueueRecommendationRun,
  useRecommendationRuns,
  useRecommendationSettings,
  useRecommendationTaskStatus,
  useUpdateRecommendationSettings,
  useExecuteRecommendationRun,
} from "@/features/ai-intelligence/queries/use-price-forecast";
import type { RecommendationSettings } from "@/lib/api/price-forecasting";

const DEFAULT_SETTINGS: RecommendationSettings = {
  isEnabled: true,
  schedulerEnabled: false,
  schedulerCron: "0 7 * * 1-5",
  schedulerTimezone: "UTC",
  universeSymbols: [],
  forecastHorizonDays: 30,
  sentimentLookbackDays: 7,
  minConfidenceThreshold: 0.65,
  buyUpsideThresholdPct: 10,
  sellDownsideThresholdPct: 10,
  strongBuyUpsideThresholdPct: 15,
  strongSellDownsideThresholdPct: 15,
  positiveForecastThresholdPct: 2,
  negativeForecastThresholdPct: 2,
  stopLossPct: 8,
  takeProfitPct: 12,
  recommendationExpiryDays: 30,
  maxPortfolioWeightForBuy: 0.1,
  allowHoldRecommendations: true,
};

export function RecommendationSettingsPanel() {
  const settingsQuery = useRecommendationSettings();
  const runsQuery = useRecommendationRuns(10);
  const updateMutation = useUpdateRecommendationSettings();
  const queueMutation = useQueueRecommendationRun();
  const executeMutation = useExecuteRecommendationRun();
  const taskStatusQuery = useRecommendationTaskStatus(queueMutation.data?.taskId);
  const [form, setForm] = React.useState<RecommendationSettings>(DEFAULT_SETTINGS);
  const [universeText, setUniverseText] = React.useState("");

  React.useEffect(() => {
    if (!settingsQuery.data) return;
    setForm(settingsQuery.data);
    setUniverseText((settingsQuery.data.universeSymbols ?? []).join(", "));
  }, [settingsQuery.data]);

  function patch<K extends keyof RecommendationSettings>(key: K, value: RecommendationSettings[K]) {
    setForm((current) => ({ ...current, [key]: value }));
  }

  return (
    <div className="mg-card space-y-5">
      <div className="flex items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-2xl bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]">
            <BrainCircuit className="h-5 w-5" />
          </div>
          <div>
            <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">Recommendation operations</h3>
            <p className="text-xs text-[var(--mg-text-muted)]">
              Configure scheduler, thresholds, and the symbol universe used for recommendation runs.
            </p>
          </div>
        </div>
        <div className="inline-flex items-center gap-2 rounded-full border border-[var(--mg-border)] px-3 py-1 text-[10px] font-bold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
          <Clock3 className="h-3.5 w-3.5" />
          {form.schedulerEnabled ? "Scheduler on" : "Scheduler off"}
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
        <label className="space-y-2 text-xs text-[var(--mg-text-secondary)]">
          <span className="block">Scheduler cron</span>
          <input
            value={form.schedulerCron}
            onChange={(e) => patch("schedulerCron", e.target.value)}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
          />
        </label>
        <label className="space-y-2 text-xs text-[var(--mg-text-secondary)]">
          <span className="block">Timezone</span>
          <input
            value={form.schedulerTimezone}
            onChange={(e) => patch("schedulerTimezone", e.target.value)}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
          />
        </label>
        <label className="space-y-2 text-xs text-[var(--mg-text-secondary)]">
          <span className="block">Forecast horizon</span>
          <input
            type="number"
            value={form.forecastHorizonDays}
            onChange={(e) => patch("forecastHorizonDays", Number(e.target.value))}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
          />
        </label>
        <label className="space-y-2 text-xs text-[var(--mg-text-secondary)]">
          <span className="block">Min confidence</span>
          <input
            type="number"
            step="0.01"
            value={form.minConfidenceThreshold}
            onChange={(e) => patch("minConfidenceThreshold", Number(e.target.value))}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
          />
        </label>
        <label className="space-y-2 text-xs text-[var(--mg-text-secondary)]">
          <span className="block">Stop loss %</span>
          <input
            type="number"
            step="0.1"
            value={form.stopLossPct}
            onChange={(e) => patch("stopLossPct", Number(e.target.value))}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
          />
        </label>
        <label className="space-y-2 text-xs text-[var(--mg-text-secondary)]">
          <span className="block">Take profit %</span>
          <input
            type="number"
            step="0.1"
            value={form.takeProfitPct}
            onChange={(e) => patch("takeProfitPct", Number(e.target.value))}
            className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
          />
        </label>
        <label className="flex items-center gap-3 rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface-hover)] px-4 py-3 text-sm text-[var(--mg-text-primary)]">
          <input
            type="checkbox"
            checked={form.isEnabled}
            onChange={(e) => patch("isEnabled", e.target.checked)}
          />
          Recommendation engine enabled
        </label>
        <label className="flex items-center gap-3 rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface-hover)] px-4 py-3 text-sm text-[var(--mg-text-primary)]">
          <input
            type="checkbox"
            checked={form.schedulerEnabled}
            onChange={(e) => patch("schedulerEnabled", e.target.checked)}
          />
          Scheduler enabled
        </label>
      </div>

      <label className="block space-y-2 text-xs text-[var(--mg-text-secondary)]">
        <span className="block">Universe symbols</span>
        <textarea
          rows={3}
          value={universeText}
          onChange={(e) => setUniverseText(e.target.value)}
          placeholder="FPT, VCB, VNM"
          className="w-full rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
        />
      </label>

      <div className="flex flex-wrap items-center gap-3">
        <button
          onClick={() =>
            updateMutation.mutate({
              ...form,
              isEnabled: !form.isEnabled,
              universeSymbols: universeText
                .split(",")
                .map((item) => item.trim().toUpperCase())
                .filter(Boolean),
            })
          }
          className={`px-4 py-2 text-xs inline-flex items-center gap-2 rounded-xl border ${
            form.isEnabled
              ? "border-rose-500/30 bg-rose-500/10 text-[var(--mg-danger)]"
              : "border-emerald-500/30 bg-emerald-500/10 text-[var(--mg-success)]"
          }`}
          disabled={updateMutation.isPending}
        >
          {form.isEnabled ? "Stop analysis" : "Start analysis"}
        </button>
        <button
          onClick={() =>
            updateMutation.mutate({
              ...form,
              universeSymbols: universeText
                .split(",")
                .map((item) => item.trim().toUpperCase())
                .filter(Boolean),
            })
          }
          className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2 text-xs"
          disabled={updateMutation.isPending}
        >
          <Save className="h-4 w-4" />
          {updateMutation.isPending ? "Saving..." : "Save settings"}
        </button>
        <button
          onClick={() =>
            executeMutation.mutate({
              symbols: universeText
                .split(",")
                .map((item) => item.trim().toUpperCase())
                .filter(Boolean),
              triggerType: "manual",
            })
          }
          className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2 text-xs"
          disabled={executeMutation.isPending}
        >
          <BrainCircuit className="h-4 w-4" />
          {executeMutation.isPending ? "Running..." : "Run now"}
        </button>
        <button
          onClick={() =>
            queueMutation.mutate({
              symbols: universeText
                .split(",")
                .map((item) => item.trim().toUpperCase())
                .filter(Boolean),
              triggerType: "manual",
            })
          }
          className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2 text-xs"
          disabled={queueMutation.isPending}
        >
          <SendHorizonal className="h-4 w-4" />
          {queueMutation.isPending ? "Queueing..." : "Queue run"}
        </button>
        {taskStatusQuery.data && (
          <span className="text-xs text-[var(--mg-text-secondary)]">
            Task {taskStatusQuery.data.taskId}: {taskStatusQuery.data.state}
          </span>
        )}
        {executeMutation.data?.run && (
          <span className="text-xs text-[var(--mg-text-secondary)]">
            Latest run: {executeMutation.data.run.status} ({executeMutation.data.run.generatedCount} symbols)
          </span>
        )}
      </div>

      <div className="overflow-x-auto rounded-2xl border border-[var(--mg-border)]">
        <table className="min-w-full text-xs">
          <thead className="bg-[var(--mg-surface-hover)]">
            <tr>
              {["Created", "Trigger", "Status", "Symbols", "Generated"].map((label) => (
                <th
                  key={label}
                  className="px-4 py-3 text-left text-[10px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]"
                >
                  {label}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-[var(--mg-border-ghost)]">
            {(runsQuery.data?.runs ?? []).map((run) => (
              <tr key={run.id}>
                <td className="px-4 py-3 text-[var(--mg-text-secondary)]">
                  {run.createdAt ? new Date(run.createdAt).toLocaleString() : "—"}
                </td>
                <td className="px-4 py-3 text-[var(--mg-text-primary)]">{run.triggerType}</td>
                <td className="px-4 py-3 text-[var(--mg-text-primary)]">{run.status}</td>
                <td className="px-4 py-3 text-[var(--mg-text-secondary)]">
                  {(run.symbols ?? []).join(", ") || "—"}
                </td>
                <td className="px-4 py-3 text-[var(--mg-text-primary)]">{run.generatedCount}</td>
              </tr>
            ))}
            {!runsQuery.isLoading && (runsQuery.data?.runs ?? []).length === 0 && (
              <tr>
                <td colSpan={5} className="px-4 py-6 text-center text-[var(--mg-text-muted)]">
                  No recommendation runs yet.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
