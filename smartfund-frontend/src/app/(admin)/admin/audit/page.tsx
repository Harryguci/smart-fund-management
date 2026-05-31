"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import {
  Calendar,
  ChevronLeft,
  ChevronRight,
  Filter,
  RefreshCw,
  RotateCcw,
  Search,
} from "lucide-react";
import { PageHeader } from "@/components/layout/page-header";
import { useAuditStream } from "@/features/admin-ops/queries/use-audit-stream";
import { parseAuditDetails } from "@/lib/api/admin/audit-details";
import type { AuditEntityType, AuditStreamFilters } from "@/lib/api/admin/types";

const PAGE_SIZE = 50;

type DraftFilters = {
  fromDate: string;
  toDate: string;
  actor: string;
  action: string;
  entityType: string;
  entityId: string;
  result: string;
};

const EMPTY_FILTERS: DraftFilters = {
  fromDate: "",
  toDate: "",
  actor: "",
  action: "",
  entityType: "",
  entityId: "",
  result: "",
};

function toAppliedFilters(draft: DraftFilters, offset: number): AuditStreamFilters {
  return {
    fromDate: draft.fromDate || undefined,
    toDate: draft.toDate || undefined,
    actor: draft.actor || undefined,
    action: draft.action || undefined,
    entityType: (draft.entityType || undefined) as AuditEntityType | undefined,
    entityId: draft.entityId || undefined,
    result: draft.result || undefined,
    limit: PAGE_SIZE,
    offset,
  };
}

function formatDetailValue(value: unknown): string {
  if (value == null) {
    return "-";
  }

  if (typeof value === "string") {
    return value;
  }

  if (typeof value === "number" || typeof value === "boolean") {
    return String(value);
  }

  return JSON.stringify(value, null, 2);
}

function getResultBadgeClass(result?: string | null): string {
  if (!result) {
    return "text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest";
  }

  switch (result.trim().toLowerCase()) {
    case "success":
      return "mg-badge mg-badge-success";
    case "failed":
    case "failure":
    case "error":
      return "mg-badge mg-badge-danger";
    default:
      return "mg-badge mg-badge-accent opacity-80";
  }
}

export default function AdminAuditPage() {
  const t = useTranslations("AdminAudit");
  const [draftFilters, setDraftFilters] = React.useState<DraftFilters>(EMPTY_FILTERS);
  const [appliedFilters, setAppliedFilters] = React.useState<DraftFilters>(EMPTY_FILTERS);
  const [offset, setOffset] = React.useState(0);
  const [selectedEntryId, setSelectedEntryId] = React.useState<string | null>(null);

  const queryFilters = React.useMemo(
    () => toAppliedFilters(appliedFilters, offset),
    [appliedFilters, offset],
  );

  const auditQuery = useAuditStream(queryFilters);
  const entries = React.useMemo(() => auditQuery.data ?? [], [auditQuery.data]);
  const selectedEntry =
    entries.find((entry) => entry.id === selectedEntryId) ?? entries[0] ?? null;
  const parsedDetails = parseAuditDetails(selectedEntry?.details);
  const detailFields = parsedDetails ? Object.entries(parsedDetails.fields) : [];
  const hasPreviousPage = offset > 0;
  const hasNextPage = entries.length === PAGE_SIZE;
  const pageNumber = Math.floor(offset / PAGE_SIZE) + 1;

  React.useEffect(() => {
    if (!entries.length) {
      setSelectedEntryId(null);
      return;
    }

    if (!selectedEntryId || !entries.some((entry) => entry.id === selectedEntryId)) {
      setSelectedEntryId(entries[0]?.id ?? null);
    }
  }, [entries, selectedEntryId]);

  function updateDraft<K extends keyof DraftFilters>(key: K, value: DraftFilters[K]) {
    setDraftFilters((current) => ({ ...current, [key]: value }));
  }

  function applyFilters() {
    setOffset(0);
    setAppliedFilters(draftFilters);
  }

  function resetFilters() {
    setDraftFilters(EMPTY_FILTERS);
    setAppliedFilters(EMPTY_FILTERS);
    setOffset(0);
  }

  return (
    <section className="space-y-8">
      <PageHeader title={t("title")} description={t("subtitle")} />

      <div className="space-y-5 rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-5">
        <div className="grid gap-4 lg:grid-cols-4">
          <div className="lg:col-span-2">
            <label className="mb-1.5 flex items-center gap-1.5 pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              <Calendar className="h-3 w-3" />
              {t("timeRange")}
            </label>
            <div className="grid gap-2 sm:grid-cols-2">
              <input
                type="date"
                className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
                value={draftFilters.fromDate}
                onChange={(event) => updateDraft("fromDate", event.target.value)}
              />
              <input
                type="date"
                className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
                value={draftFilters.toDate}
                onChange={(event) => updateDraft("toDate", event.target.value)}
              />
            </div>
          </div>

          <div>
            <label className="mb-1.5 flex items-center gap-1.5 pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              <Search className="h-3 w-3" />
              {t("actor")}
            </label>
            <input
              type="text"
              placeholder={t("placeholderActor")}
              className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              value={draftFilters.actor}
              onChange={(event) => updateDraft("actor", event.target.value)}
            />
          </div>

          <div>
            <label className="mb-1.5 flex items-center gap-1.5 pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              <Search className="h-3 w-3" />
              {t("activity")}
            </label>
            <input
              type="text"
              placeholder={t("placeholderAction")}
              className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              value={draftFilters.action}
              onChange={(event) => updateDraft("action", event.target.value)}
            />
          </div>

          <div>
            <label className="mb-1.5 flex items-center gap-1.5 pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              <Filter className="h-3 w-3" />
              {t("category")}
            </label>
            <select
              className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              value={draftFilters.entityType}
              onChange={(event) => updateDraft("entityType", event.target.value)}
            >
              <option value="">{t("allCategories")}</option>
              <option value="fund">{t("catFund")}</option>
              <option value="investor">{t("catInvestor")}</option>
              <option value="transaction">{t("catTransaction")}</option>
              <option value="compliance">{t("catCompliance")}</option>
              <option value="system">{t("catSystem")}</option>
            </select>
          </div>

          <div>
            <label className="mb-1.5 flex items-center gap-1.5 pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              <Filter className="h-3 w-3" />
              {t("result")}
            </label>
            <select
              className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              value={draftFilters.result}
              onChange={(event) => updateDraft("result", event.target.value)}
            >
              <option value="">{t("allResults")}</option>
              <option value="Success">{t("resultSuccess")}</option>
              <option value="Failed">{t("resultFailed")}</option>
              <option value="Pending">{t("resultPending")}</option>
            </select>
          </div>

          <div className="lg:col-span-2">
            <label className="mb-1.5 flex items-center gap-1.5 pl-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              <Search className="h-3 w-3" />
              {t("subjectId")}
            </label>
            <input
              type="text"
              placeholder={t("placeholderEntityId")}
              className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              value={draftFilters.entityId}
              onChange={(event) => updateDraft("entityId", event.target.value)}
            />
          </div>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="text-xs text-[var(--mg-text-muted)]">
            {t("pageSummary", { page: pageNumber, count: entries.length, pageSize: PAGE_SIZE })}
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              className="inline-flex h-10 items-center gap-2 rounded-lg border border-[var(--mg-border)] px-3 text-sm font-medium text-[var(--mg-text-secondary)] transition hover:bg-[var(--mg-surface-hover)]"
              onClick={() => auditQuery.refetch()}
            >
              <RefreshCw className="h-4 w-4" />
              {t("refresh")}
            </button>
            <button
              type="button"
              className="inline-flex h-10 items-center gap-2 rounded-lg border border-[var(--mg-border)] px-3 text-sm font-medium text-[var(--mg-text-secondary)] transition hover:bg-[var(--mg-surface-hover)]"
              onClick={resetFilters}
            >
              <RotateCcw className="h-4 w-4" />
              {t("reset")}
            </button>
            <button
              type="button"
              className="inline-flex h-10 items-center gap-2 rounded-lg bg-[var(--mg-accent-start)] px-4 text-sm font-semibold text-white transition hover:opacity-90"
              onClick={applyFilters}
            >
              <Search className="h-4 w-4" />
              {t("apply")}
            </button>
          </div>
        </div>
      </div>

      <div className="mg-card overflow-hidden p-0">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
            <thead className="bg-[var(--mg-bg-subtle)]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colTimestamp")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colOperator")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colActivity")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colSubject")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colStatus")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
              {auditQuery.isLoading ? (
                <tr>
                  <td colSpan={5} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <div className="h-8 w-8 animate-spin rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)]" />
                      <span className="text-sm font-medium text-[var(--mg-text-muted)]">{t("scanning")}</span>
                    </div>
                  </td>
                </tr>
              ) : auditQuery.isError ? (
                <tr>
                  <td colSpan={5} className="px-6 py-12 text-center text-sm text-[var(--mg-text-muted)]">
                    {t("loadError")}
                  </td>
                </tr>
              ) : entries.length === 0 ? (
                <tr>
                  <td colSpan={5} className="px-6 py-20 text-center text-sm font-medium text-[var(--mg-text-muted)]">
                    {t("noEntries")}
                  </td>
                </tr>
              ) : (
                entries.map((entry) => {
                  const isSelected = entry.id === selectedEntry?.id;
                  return (
                    <tr
                      key={entry.id}
                      className={`cursor-pointer transition-all duration-200 ${
                        isSelected ? "bg-[var(--mg-accent-start)]/10" : "hover:bg-[var(--mg-surface-hover)]"
                      }`}
                      onClick={() => setSelectedEntryId(entry.id)}
                    >
                      <td className="whitespace-nowrap px-6 py-5 text-xs font-bold text-[var(--mg-text-secondary)]">
                        {new Date(entry.timestamp).toLocaleString()}
                      </td>
                      <td className="px-6 py-5">
                        <div className="text-sm font-bold text-[var(--mg-text-primary)]">
                          {entry.userName ?? entry.userId}
                        </div>
                        {entry.userName ? (
                          <div className="mt-1 text-xs text-[var(--mg-text-muted)]">{entry.userId}</div>
                        ) : null}
                      </td>
                      <td className="px-6 py-5 text-sm font-medium text-[var(--mg-text-secondary)]">
                        {entry.action}
                      </td>
                      <td className="px-6 py-5">
                        <div className="flex flex-col gap-0.5">
                          <span className="text-[10px] font-bold uppercase tracking-wider text-[var(--mg-text-muted)]">
                            {entry.entityType}
                          </span>
                          <span className="text-xs font-bold text-[var(--mg-text-secondary)]">
                            {entry.entityDisplay ?? entry.entityId}
                          </span>
                        </div>
                      </td>
                      <td className="whitespace-nowrap px-6 py-5">
                        {entry.result ? (
                          <span className={getResultBadgeClass(entry.result)}>{entry.result}</span>
                        ) : (
                          <span className={getResultBadgeClass()}>{t("pending")}</span>
                        )}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-[var(--mg-border-ghost)] px-6 py-4">
          <div className="text-xs text-[var(--mg-text-muted)]">
            {t("pageSummary", { page: pageNumber, count: entries.length, pageSize: PAGE_SIZE })}
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              className="inline-flex h-9 items-center gap-1 rounded-lg border border-[var(--mg-border)] px-3 text-sm text-[var(--mg-text-secondary)] disabled:cursor-not-allowed disabled:opacity-50"
              onClick={() => setOffset((current) => Math.max(current - PAGE_SIZE, 0))}
              disabled={!hasPreviousPage || auditQuery.isLoading}
            >
              <ChevronLeft className="h-4 w-4" />
              {t("previous")}
            </button>
            <button
              type="button"
              className="inline-flex h-9 items-center gap-1 rounded-lg border border-[var(--mg-border)] px-3 text-sm text-[var(--mg-text-secondary)] disabled:cursor-not-allowed disabled:opacity-50"
              onClick={() => setOffset((current) => current + PAGE_SIZE)}
              disabled={!hasNextPage || auditQuery.isLoading}
            >
              {t("next")}
              <ChevronRight className="h-4 w-4" />
            </button>
          </div>
        </div>
      </div>

      {selectedEntry ? (
        <div className="mg-card space-y-6">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)]">{t("entryAnalysis")}</h3>
            <p className="mt-1 text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {t("metadataVerification")}
            </p>
          </div>

          <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
            <div className="rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
              <p className="mb-2 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("immutableId")}</p>
              <code className="break-all text-sm font-bold text-[var(--mg-accent-start)]">{selectedEntry.id}</code>
            </div>
            <div className="rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
              <p className="mb-2 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("actor")}</p>
              <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{selectedEntry.userName ?? selectedEntry.userId}</p>
              {selectedEntry.userName ? (
                <p className="mt-1 break-all text-xs text-[var(--mg-text-muted)]">{selectedEntry.userId}</p>
              ) : null}
            </div>
            <div className="rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
              <p className="mb-2 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("subject")}</p>
              <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{selectedEntry.entityDisplay ?? selectedEntry.entityId}</p>
              <p className="mt-1 break-all text-xs text-[var(--mg-text-muted)]">
                {selectedEntry.entityType} · {selectedEntry.entityId}
              </p>
            </div>
            <div className="rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
              <p className="mb-2 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("result")}</p>
              {selectedEntry.result ? (
                <span className={getResultBadgeClass(selectedEntry.result)}>{selectedEntry.result}</span>
              ) : (
                <span className={getResultBadgeClass()}>{t("pending")}</span>
              )}
              <p className="mt-2 text-xs text-[var(--mg-text-muted)]">
                {new Date(selectedEntry.timestamp).toLocaleString()}
              </p>
            </div>
          </div>

          <div className="grid gap-4 xl:grid-cols-[minmax(0,2fr)_minmax(280px,1fr)]">
            <div className="rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
              <p className="mb-4 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("details")}</p>
              {detailFields.length ? (
                <div className="space-y-3">
                  {detailFields.map(([key, value]) => (
                    <div key={key} className="rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg)] p-3">
                      <p className="mb-1 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{key}</p>
                      <pre className="whitespace-pre-wrap break-words text-sm text-[var(--mg-text-secondary)]">
                        {formatDetailValue(value)}
                      </pre>
                    </div>
                  ))}
                </div>
              ) : parsedDetails?.rawText ? (
                <pre className="whitespace-pre-wrap break-words text-sm text-[var(--mg-text-secondary)]">
                  {parsedDetails.rawText}
                </pre>
              ) : (
                <p className="text-sm text-[var(--mg-text-muted)]">{t("noDetails")}</p>
              )}
            </div>

            <div className="space-y-4 rounded-lg border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-4">
              <div>
                <p className="mb-2 text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("metadataVerification")}</p>
                <div className="space-y-3">
                  <div>
                    <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("sourceService")}</p>
                    <p className="mt-1 break-all text-sm text-[var(--mg-text-secondary)]">
                      {parsedDetails?.sourceService ?? t("notAvailable")}
                    </p>
                  </div>
                  <div>
                    <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{t("correlationId")}</p>
                    <p className="mt-1 break-all text-sm text-[var(--mg-text-secondary)]">
                      {parsedDetails?.correlationId ?? t("notAvailable")}
                    </p>
                  </div>
                </div>
              </div>

              <div className="border-t border-[var(--mg-border-ghost)] pt-4">
                <p className="text-sm leading-relaxed text-[var(--mg-text-secondary)]">{t("detailNote")}</p>
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </section>
  );
}
