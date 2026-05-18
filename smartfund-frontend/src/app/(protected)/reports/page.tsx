"use client";

import type { Route } from "next";
import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { ArrowRight, FileText, Loader2 } from "lucide-react";
import { getInvestorReports } from "@/lib/api/reports";
import { toDisplayDate } from "./report-utils";

const inputClassName =
  "w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35";

const reportTypeOptions = [
  "Fund Performance",
  "NAV Commentary",
  "Market Outlook",
  "Risk & Compliance",
  "Investor Update",
  "Operations Review",
];

export default function InvestorReportsPage() {
  const t = useTranslations("ManagedReportsInvestor");
  const { data: session } = useSession();
  const accessToken = session?.accessToken;

  const [filterReportType, setFilterReportType] = useState("");

  const reportsQuery = useQuery({
    queryKey: ["managedReportsInvestor", accessToken, filterReportType],
    queryFn: () =>
      getInvestorReports(accessToken!, {
        reportType: filterReportType || undefined,
      }),
    enabled: !!accessToken,
  });

  const items = reportsQuery.data?.items ?? [];

  return (
    <section className="space-y-6">
      <datalist id="investor-managed-report-type-options">
        {reportTypeOptions.map((option) => (
          <option key={option} value={option} />
        ))}
      </datalist>

      <div>
        <h1 className="text-2xl font-semibold text-[var(--mg-text-primary)]">{t("title")}</h1>
        <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
      </div>

      <div className="mg-card p-4">
        <input
          list="investor-managed-report-type-options"
          className={inputClassName}
          value={filterReportType}
          onChange={(event) => setFilterReportType(event.target.value)}
          placeholder={t("filterTypePlaceholder")}
        />
      </div>

      <div className="grid gap-4 lg:grid-cols-2">
        {reportsQuery.isLoading ? (
          <div className="mg-card flex items-center gap-2 p-6 text-[var(--mg-text-secondary)] lg:col-span-2">
            <Loader2 className="h-5 w-5 animate-spin" />
            {t("loading")}
          </div>
        ) : items.length === 0 ? (
          <div className="mg-card py-10 text-center text-[var(--mg-text-secondary)] lg:col-span-2">
            <FileText className="mx-auto h-8 w-8 text-[var(--mg-text-muted)]" />
            <p className="mt-3">{t("empty")}</p>
          </div>
        ) : (
          items.map((report) => (
            <article key={report.id} className="mg-card space-y-4 p-5">
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="flex flex-wrap gap-2">
                    <span className="rounded-full border border-[var(--mg-border)] px-2.5 py-1 text-xs text-[var(--mg-text-secondary)]">
                      {report.reportType}
                    </span>
                    <span className="rounded-full bg-emerald-500/15 px-2.5 py-1 text-xs text-emerald-700">
                      {t("published")}
                    </span>
                  </div>
                  <h2 className="mt-3 truncate text-lg font-semibold text-[var(--mg-text-primary)]">
                    {report.title}
                  </h2>
                  <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
                    {report.summary || t("noSummary")}
                  </p>
                </div>
                <span className="rounded-full border border-[var(--mg-border)] px-3 py-1 text-xs text-[var(--mg-text-secondary)]">
                  {report.attachmentCount} {t("attachments")}
                </span>
              </div>

              <div className="flex flex-wrap gap-3 text-xs text-[var(--mg-text-muted)]">
                <span>
                  {t("publishedAt", {
                    date: toDisplayDate(report.publishedAtUtc ?? report.createdAtUtc),
                  })}
                </span>
                <span>{t("previewable", { count: report.previewableAttachmentCount })}</span>
              </div>

              <div className="flex flex-wrap gap-2">
                <Link
                  href={`/reports/${report.id}` as Route}
                  className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2 text-sm"
                >
                  <ArrowRight className="h-4 w-4" />
                  {t("viewReport")}
                </Link>
              </div>
            </article>
          ))
        )}
      </div>
    </section>
  );
}
