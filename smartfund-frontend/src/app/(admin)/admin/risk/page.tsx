"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { PageHeader } from "@/components/layout/page-header";
import { useComplianceAction, useComplianceBreaches } from "@/features/compliance-lite/hooks";
import { useFundRagQuery } from "@/features/admin-ops/queries/use-fund-rag";
import { MarketSentimentPulse } from "@/features/admin-ops/components/market-sentiment-pulse";
import { AlertCircle, ShieldAlert, CheckCircle, XCircle, Brain } from "lucide-react";

export default function AdminRiskPage() {
  const t = useTranslations("AdminRisk");
  const [status, setStatus] = React.useState<string | undefined>("open");
  const [severity, setSeverity] = React.useState<string | undefined>();
  const breachesQuery = useComplianceBreaches({
    status: status as any,
    severity: severity as any,
  });
  const actionMutation = useComplianceAction();

  const [selectedBreachId, setSelectedBreachId] = React.useState<string | null>(null);
  const [comment, setComment] = React.useState("");
  const selectedBreach = breachesQuery.data?.find((b) => b.id === selectedBreachId) ?? null;
  const ragMutation = useFundRagQuery(selectedBreach?.fundId);

  return (
    <section className="space-y-8">
      <PageHeader title={t("title")} description={t("subtitle")} />

      <div className="flex flex-wrap items-center gap-6 bg-[var(--mg-bg-subtle)] p-5 rounded-2xl border border-[var(--mg-border-ghost)]">
        <div className="flex items-center gap-4 flex-1 min-w-[300px]">
           <div className="flex flex-col gap-1.5 flex-1">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">
              {t("breachStatus")}
            </label>
            <select
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all appearance-none"
              value={status ?? ""}
              onChange={(e) => setStatus(e.target.value || undefined)}
            >
              <option value="" className="bg-[var(--mg-bg)]">{t("showAll")}</option>
              <option value="open" className="bg-[var(--mg-bg)]">{t("openAlerts")}</option>
              <option value="investigating" className="bg-[var(--mg-bg)]">{t("inProgress")}</option>
              <option value="approved" className="bg-[var(--mg-bg)]">{t("resolvedApprove")}</option>
              <option value="rejected" className="bg-[var(--mg-bg)]">{t("resolvedReject")}</option>
              <option value="closed" className="bg-[var(--mg-bg)]">{t("closed")}</option>
            </select>
           </div>
           <div className="flex flex-col gap-1.5 flex-1">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">
              {t("severity")}
            </label>
            <select
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all appearance-none"
              value={severity ?? ""}
              onChange={(e) => setSeverity(e.target.value || undefined)}
            >
              <option value="" className="bg-[var(--mg-bg)]">{t("allSeverities")}</option>
              <option value="low" className="bg-[var(--mg-bg)]">{t("low")}</option>
              <option value="medium" className="bg-[var(--mg-bg)]">{t("medium")}</option>
              <option value="high" className="bg-[var(--mg-bg)]">{t("high")}</option>
              <option value="critical" className="bg-[var(--mg-bg)]">{t("critical")}</option>
            </select>
           </div>
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
            <thead className="bg-[var(--mg-bg-subtle)]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colPortfolio")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colRule")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colSeverity")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colStatus")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colMetrics")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colOpened")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
              {breachesQuery.isLoading ? (
                <tr>
                  <td colSpan={6} className="px-6 py-20 text-center">
                    <div className="w-8 h-8 mx-auto border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] rounded-full animate-spin mb-3" />
                    <span className="text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">{t("scanning")}</span>
                  </td>
                </tr>
              ) : breachesQuery.data?.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium">{t("noBreaches")}</td>
                </tr>
              ) : (
                breachesQuery.data?.map((breach) => {
                  const isSelected = breach.id === selectedBreachId;
                  const isCritical = breach.severity === 'critical' || breach.severity === 'high';
                  return (
                    <tr
                      key={breach.id}
                      className={`transition-all duration-200 cursor-pointer group ${
                        isSelected ? "bg-[var(--mg-accent-start)]/10" : "hover:bg-[var(--mg-surface-hover)]"
                      }`}
                      onClick={() => setSelectedBreachId(breach.id)}
                    >
                      <td className="px-6 py-5 whitespace-nowrap">
                        <div className="flex flex-col">
                          <span className={`text-sm font-bold transition-colors ${isSelected ? 'text-[var(--mg-accent-start)]' : 'text-[var(--mg-text-primary)]'}`}>{breach.fundName}</span>
                          <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase mt-0.5">{breach.fundId}</span>
                        </div>
                      </td>
                      <td className="px-6 py-5">
                        <div className="flex flex-col max-w-[240px]">
                          <span className="text-sm font-bold text-[var(--mg-text-secondary)]">{breach.ruleCode}</span>
                          <span className="text-[10px] font-medium text-[var(--mg-text-secondary)] mt-0.5 truncate italic">
                            {breach.ruleDescription}
                          </span>
                        </div>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        <span className={`mg-badge ${isCritical ? 'bg-rose-500/10 text-rose-400 border border-rose-500/20 shadow-[0_0_8px_rgba(244,63,94,0.15)]' : 'bg-orange-500/10 text-orange-400 border border-orange-500/20'}`}>
                          {breach.severity}
                        </span>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                         <span className={`mg-badge ${breach.status === 'open' ? 'mg-badge-accent font-bold' : 'bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]'}`}>
                            {breach.status}
                         </span>
                      </td>
                      <td className="px-6 py-5 text-right whitespace-nowrap">
                        <div className="flex flex-col">
                          <span className="text-sm font-bold text-rose-400 mg-data leading-none drop-shadow-[0_0_4px_rgba(244,63,94,0.2)]">
                            {breach.metricValue.toLocaleString()} {breach.currency}
                          </span>
                          <span className="text-[10px] font-bold text-[var(--mg-text-muted)] mt-1.5 uppercase tracking-wider">
                            {t("limitLabel")} {breach.limitValue.toLocaleString()}
                          </span>
                        </div>
                      </td>
                      <td className="px-6 py-5 text-right whitespace-nowrap text-xs font-bold text-[var(--mg-text-muted)] mg-data opacity-70">
                        {new Date(breach.openedAt).toLocaleDateString()}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>

      {selectedBreach && (
        <div className="mg-card h-fit flex flex-col gap-8 bg-gradient-to-br from-white/[0.05] to-transparent">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-xl bg-rose-500/10 border border-rose-500/20 flex items-center justify-center text-rose-400 shadow-[0_0_12px_rgba(244,63,94,0.2)]">
                <AlertCircle className="w-5 h-5" />
              </div>
              <div>
                <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight leading-none">{t("breachResolution")}</h3>
                <p className="text-xs text-[var(--mg-text-muted)] mt-1.5 font-bold uppercase tracking-wider">{t("incidentDoc")}</p>
              </div>
            </div>
            <div className="flex items-center gap-2">
               <span className="text-[10px] font-black text-rose-500/50 uppercase tracking-[0.2em]">{t("priority", { severity: selectedBreach.severity })}</span>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
            <div className="space-y-6">
               <div className="bg-[var(--mg-bg-subtle)] p-5 rounded-2xl border border-[var(--mg-border-ghost)] relative overflow-hidden">
                  <div className="absolute top-0 right-0 p-3 opacity-10">
                    <ShieldAlert className="w-12 h-12" />
                  </div>
                  <p className="text-[10px] font-black text-[var(--mg-text-muted)] uppercase tracking-widest mb-3">{t("ruleDefinition")}</p>
                  <p className="text-base font-bold text-[var(--mg-text-primary)] mb-2">{selectedBreach.ruleCode}</p>
                  <p className="text-sm text-[var(--mg-text-secondary)] leading-relaxed">{selectedBreach.ruleDescription}</p>
               </div>

               <div className="space-y-4 pt-2">
                <p className="text-[10px] font-black text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">{t("operationalMetrics")}</p>
                <div className="grid grid-cols-3 gap-3">
                  <div className="bg-[var(--mg-bg-subtle)] p-3 rounded-xl border border-[var(--mg-border-ghost)]">
                    <p className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">{t("observed")}</p>
                    <p className="text-sm font-bold text-rose-400 mg-data leading-none">{selectedBreach.metricValue.toLocaleString()}</p>
                  </div>
                  <div className="bg-[var(--mg-bg-subtle)] p-3 rounded-xl border border-[var(--mg-border-ghost)]">
                     <p className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">{t("threshold")}</p>
                     <p className="text-sm font-bold text-[var(--mg-text-primary)] mg-data leading-none">{selectedBreach.limitValue.toLocaleString()}</p>
                  </div>
                  <div className="bg-[var(--mg-bg-subtle)] p-3 rounded-xl border border-[var(--mg-border-ghost)]">
                     <p className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1.5">{t("asset")}</p>
                     <p className="text-sm font-bold text-[var(--mg-text-secondary)] leading-none">{selectedBreach.currency ?? t("unitsFallback")}</p>
                  </div>
                </div>
               </div>
            </div>

            <div className="space-y-6">
              <form className="space-y-4" onSubmit={(e) => e.preventDefault()}>
                <div className="flex flex-col gap-2">
                  <label className="text-[10px] font-black text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">{t("resolutionComment")}</label>
                  <textarea
                    className="w-full h-32 rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
                    value={comment}
                    onChange={(e) => setComment(e.target.value)}
                    placeholder={t("commentPlaceholder")}
                  />
                </div>
                
                <div className="flex flex-wrap items-center gap-3">
                  <button
                    onClick={() => actionMutation.mutate({ breachId: selectedBreach.id, payload: { action: "approve", comment } })}
                    disabled={actionMutation.isPending || !comment.trim()}
                    className="flex-1 min-w-[120px] bg-[var(--mg-success)]/10 text-[var(--mg-success)] hover:bg-[var(--mg-success)] hover:text-[var(--mg-text-primary)] border border-[var(--mg-success)]/20 px-4 py-2.5 rounded-xl text-xs font-bold uppercase tracking-widest transition-all disabled:opacity-30 flex items-center justify-center gap-2"
                  >
                    <CheckCircle className="w-3.5 h-3.5" /> {t("approve")}
                  </button>
                  <button
                    onClick={() => actionMutation.mutate({ breachId: selectedBreach.id, payload: { action: "reject", comment } })}
                    disabled={actionMutation.isPending || !comment.trim()}
                    className="flex-1 min-w-[120px] bg-red-500/10 text-red-400 hover:bg-red-500 hover:text-[var(--mg-text-primary)] border border-red-500/20 px-4 py-2.5 rounded-xl text-xs font-bold uppercase tracking-widest transition-all disabled:opacity-30 flex items-center justify-center gap-2"
                  >
                    <XCircle className="w-3.5 h-3.5" /> {t("reject")}
                  </button>
                </div>
                
                <button
                   onClick={() => actionMutation.mutate({ breachId: selectedBreach.id, payload: { action: "investigating", comment } })}
                   disabled={actionMutation.isPending || !comment.trim()}
                   className="w-full bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)] hover:bg-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] border border-[var(--mg-accent-start)]/20 px-4 py-2.5 rounded-xl text-[10px] font-bold uppercase tracking-[0.15em] transition-all disabled:opacity-30"
                >
                  {t("markInvestigating")}
                </button>
                
                {actionMutation.isSuccess && <p className="text-center text-xs text-[var(--mg-success)] font-bold animate-pulse">{t("actionSuccess")}</p>}
              </form>
            </div>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-[1fr_400px] gap-8 pt-6 border-t border-[var(--mg-border-ghost)]">
             <div className="space-y-4">
                <div className="flex items-center justify-between pl-1">
                  <div className="flex items-center gap-2">
                    <Brain className="w-4 h-4 text-indigo-400" />
                    <span className="text-[10px] font-black text-[var(--mg-text-muted)] uppercase tracking-widest">{t("aiContext")}</span>
                  </div>
                  <button 
                    className="mg-btn-secondary py-1.5 px-4 text-[10px] border-indigo-500/30 text-indigo-300 hover:bg-indigo-500/10"
                    disabled={ragMutation.isPending}
                    onClick={() => {
                        const q = `Explain why exceeding rule ${selectedBreach.ruleCode} for fund ${selectedBreach.fundName} (metric ${selectedBreach.metricValue} vs limit ${selectedBreach.limitValue}) is a risk condition.`;
                        ragMutation.mutate({
                          question: q,
                          context: { view: "risk" },
                        });
                    }}
                  >
                    {ragMutation.isPending ? t("analysing") : t("analyseRootCause")}
                  </button>
                </div>
                
                <div className="bg-[var(--mg-bg-subtle)] rounded-2xl border border-[var(--mg-border-ghost)] p-5 min-h-[140px] relative overflow-hidden">
                   {ragMutation.isPending && (
                     <div className="flex flex-col gap-4">
                        <div className="h-4 w-3/4 bg-[var(--mg-bg-subtle)] rounded-md animate-pulse" />
                        <div className="h-4 w-5/6 bg-[var(--mg-bg-subtle)] rounded-md animate-pulse" />
                     </div>
                   )}
                   {ragMutation.data && (
                      <p className="text-sm text-[var(--mg-text-secondary)] leading-relaxed italic border-l-2 border-indigo-500/40 pl-4 py-1">
                        {ragMutation.data.answer}
                      </p>
                   )}
                   {!ragMutation.data && !ragMutation.isPending && (
                     <p className="text-xs text-[var(--mg-text-muted)] font-medium text-center py-6">{t("intelligenceAwaiting")}</p>
                   )}
                </div>
             </div>

             <div className="space-y-4">
                <span className="text-[10px] font-black text-[var(--mg-text-muted)] uppercase tracking-widest pl-1 leading-none block mb-1">{t("marketCorrelation")}</span>
                <MarketSentimentPulse tickers={[selectedBreach.fundId]} />
             </div>
          </div>
        </div>
      )}
    </section>
  );
}
