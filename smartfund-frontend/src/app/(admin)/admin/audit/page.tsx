"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useAuditStream } from "@/features/admin-ops/queries/use-audit-stream";
import type { AuditEntityType } from "@/lib/api/admin/types";
import { Search, Calendar, Filter } from "lucide-react";

export default function AdminAuditPage() {
  const t = useTranslations("AdminAudit");
  const [fromDate, setFromDate] = React.useState<string | undefined>();
  const [toDate, setToDate] = React.useState<string | undefined>();
  const [action, setAction] = React.useState<string | undefined>();
  const [entityType, setEntityType] = React.useState<string | undefined>();
  const [selectedEntryId, setSelectedEntryId] = React.useState<string | null>(null);

  const auditQuery = useAuditStream({
    fromDate,
    toDate,
    action,
    entityType: entityType as AuditEntityType | undefined,
  });

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">{t("title")}</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <div className="flex flex-wrap items-center gap-6 bg-white/5 p-5 rounded-2xl border border-white/5">
        <div className="flex items-center gap-4 flex-1 min-w-[300px]">
          <div className="flex flex-col gap-1.5 flex-1">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Calendar className="w-3 h-3" /> {t("timeRange")}
            </label>
            <div className="flex items-center gap-2">
              <input
                type="date"
                className="h-10 flex-1 bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={fromDate ?? ""}
                onChange={(e) => setFromDate(e.target.value || undefined)}
              />
              <span className="text-[var(--mg-text-muted)]">—</span>
              <input
                type="date"
                className="h-10 flex-1 bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={toDate ?? ""}
                onChange={(e) => setToDate(e.target.value || undefined)}
              />
            </div>
          </div>
          <div className="flex flex-col gap-1.5 flex-1">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Search className="w-3 h-3" /> {t("keyword")}
            </label>
            <input
              type="text"
              placeholder={t("placeholderAction")}
              className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={action ?? ""}
              onChange={(e) => setAction(e.target.value || undefined)}
            />
          </div>
          <div className="flex flex-col gap-1.5 w-48">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Filter className="w-3 h-3" /> {t("category")}
            </label>
            <select
              className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all appearance-none"
              value={entityType ?? ""}
              onChange={(e) => setEntityType(e.target.value || undefined)}
            >
              <option value="" className="bg-[var(--mg-bg)]">
                {t("allCategories")}
              </option>
              <option value="fund" className="bg-[var(--mg-bg)]">
                {t("catFund")}
              </option>
              <option value="investor" className="bg-[var(--mg-bg)]">
                {t("catInvestor")}
              </option>
              <option value="transaction" className="bg-[var(--mg-bg)]">
                {t("catTransaction")}
              </option>
              <option value="compliance" className="bg-[var(--mg-bg)]">
                {t("catCompliance")}
              </option>
              <option value="system" className="bg-[var(--mg-bg)]">
                {t("catSystem")}
              </option>
            </select>
          </div>
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-white/5">
            <thead className="bg-white/[0.02]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colTimestamp")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colOperator")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colActivity")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colSubject")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colStatus")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-white/5 bg-transparent">
              {auditQuery.isLoading ? (
                <tr>
                  <td colSpan={5} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
                      <span className="text-sm text-[var(--mg-text-muted)] font-medium">{t("scanning")}</span>
                    </div>
                  </td>
                </tr>
              ) : auditQuery.data?.length === 0 ? (
                <tr>
                  <td colSpan={5} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium">
                    {t("noEntries")}
                  </td>
                </tr>
              ) : (
                auditQuery.data?.map((entry) => {
                  const isSelected = entry.id === selectedEntryId;
                  return (
                    <tr
                      key={entry.id}
                      className={`transition-all duration-200 cursor-pointer group ${
                        isSelected ? "bg-[var(--mg-accent-start)]/10" : "hover:bg-white/[0.03]"
                      }`}
                      onClick={() => setSelectedEntryId(entry.id)}
                    >
                      <td className="px-6 py-5 whitespace-nowrap text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                        {new Date(entry.timestamp).toLocaleString(undefined, {
                          month: "short",
                          day: "2-digit",
                          hour: "2-digit",
                          minute: "2-digit",
                          second: "2-digit",
                        })}
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        <div className="text-sm font-bold text-white group-hover:text-[var(--mg-accent-start)] transition-colors">
                          {entry.userName ?? entry.userId}
                        </div>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        <span className="text-sm font-medium text-white/90">{entry.action}</span>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        <div className="flex flex-col">
                          <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mb-0.5">{entry.entityType}</span>
                          <span className="text-xs font-bold text-[var(--mg-text-secondary)]">{entry.entityDisplay ?? entry.entityId}</span>
                        </div>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap">
                        {entry.result ? (
                          <span className={`mg-badge ${entry.result === "Success" ? "mg-badge-success" : "mg-badge-accent opacity-80"}`}>
                            {entry.result}
                          </span>
                        ) : (
                          <span className="text-[10px] font-bold text-white/20 uppercase tracking-widest">{t("pending")}</span>
                        )}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>

      {selectedEntryId && (
        <div className="mg-card bg-gradient-to-br from-white/[0.05] to-transparent">
          <div className="flex items-center gap-3 mb-6">
            <div className="w-10 h-10 rounded-xl bg-white/5 border border-white/10 flex items-center justify-center text-[var(--mg-text-secondary)]">
              <Search className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-lg font-bold text-white tracking-tight leading-none">{t("entryAnalysis")}</h3>
              <p className="text-xs text-[var(--mg-text-muted)] uppercase tracking-widest mt-1.5 font-bold">{t("metadataVerification")}</p>
            </div>
          </div>

          <div className="space-y-4">
            <div className="bg-black/20 p-4 rounded-xl border border-white/5">
              <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest mb-2">{t("immutableId")}</p>
              <code className="text-sm text-[var(--mg-accent-start)] font-mono font-bold break-all">{selectedEntryId}</code>
            </div>

            <p className="text-sm text-[var(--mg-text-secondary)] leading-relaxed italic opacity-80 pl-2 border-l-2 border-white/10">{t("detailNote")}</p>
          </div>
        </div>
      )}
    </section>
  );
}
