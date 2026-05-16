"use client";

import { useAdminInvestors } from "@/features/admin/queries/use-admin-investors";
import { useState } from "react";
import { PageHeader } from "@/components/layout/page-header";
import Link from "next/link";
import type { Route } from "next";
import {
  ChevronLeft,
  ChevronRight,
  MoreHorizontal,
  Hash,
  Loader2,
  Mail,
  Search,
  ShieldCheck,
  User,
  UserPlus,
  Users,
  UsersRound,
} from "lucide-react";
import { useTranslations } from "next-intl";
import {
  investorStatusBadgeClassName,
  normalizeInvestorStatusKey,
} from "@/lib/i18n/investor-status";

export default function AdminInvestorsPage() {
  const t = useTranslations("Investor");
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const formatStatus = (status: unknown) => {
    const key = normalizeInvestorStatusKey(status);
    return t(`status.${key}` as Parameters<typeof t>[0]);
  };
  
  const { data, isLoading } = useAdminInvestors({
    skipCount: (page - 1) * pageSize,
    maxResultCount: pageSize,
  });

  return (
    <div className="space-y-8">
      <PageHeader
        title={t('pageTitle')}
        description={t('description')}
        action={
          <Link
            href={"/admin/investors/new" as Route}
            className="mg-btn-primary inline-flex items-center gap-2 py-2.5 px-5 text-sm"
          >
            <UserPlus className="h-4 w-4 shrink-0" aria-hidden />
            {t("createInvestor")}
          </Link>
        }
      />

      <div className="flex items-center justify-between bg-[var(--mg-bg-subtle)] p-4 rounded-2xl border border-[var(--mg-border-ghost)]">
        <div className="relative w-full max-w-sm">
          <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
            <Search className="h-4 w-4 text-[var(--mg-text-muted)]" />
          </div>
          <input
            type="text"
            className="block w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] py-2.5 pl-11 pr-4 text-sm text-[var(--mg-text-primary)] placeholder-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all"
            placeholder={t('searchPlaceholder')}
          />
        </div>
        <div className="inline-flex items-center gap-2 text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-widest bg-[var(--mg-bg-subtle)] px-3 py-1.5 rounded-lg border border-[var(--mg-border-ghost)]">
          <Users className="h-4 w-4 text-[var(--mg-accent-start)] opacity-90" aria-hidden />
          {t("totalCount", { count: data?.totalCount ?? 0 })}
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
            <thead className="bg-[var(--mg-bg-subtle)]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                  <span className="inline-flex items-center gap-2">
                    <User className="h-3.5 w-3.5 opacity-80" aria-hidden />
                    {t("columns.nameAndEmail")}
                  </span>
                </th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                  <span className="inline-flex items-center gap-2">
                    <Hash className="h-3.5 w-3.5 opacity-80" aria-hidden />
                    {t("columns.identityNumber")}
                  </span>
                </th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                  <span className="inline-flex items-center gap-2">
                    <ShieldCheck className="h-3.5 w-3.5 opacity-80" aria-hidden />
                    {t("columns.status")}
                  </span>
                </th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                  <span className="inline-flex items-center justify-end gap-2 w-full">
                    <MoreHorizontal className="h-3.5 w-3.5 opacity-80" aria-hidden />
                    {t("columns.actions")}
                  </span>
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
              {isLoading ? (
                <tr>
                  <td colSpan={4} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <Loader2
                        className="h-8 w-8 text-[var(--mg-accent-start)] animate-spin"
                        aria-hidden
                      />
                      <span className="text-sm text-[var(--mg-text-muted)] font-medium">Loading investors...</span>
                    </div>
                  </td>
                </tr>
              ) : (!data?.items || data.items.length === 0) ? (
                <tr>
                  <td colSpan={4} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-2">
                      <UsersRound
                        className="h-12 w-12 text-[var(--mg-text-muted)] opacity-40"
                        strokeWidth={1.25}
                        aria-hidden
                      />
                      <span className="text-sm text-[var(--mg-text-muted)] font-medium">
                        No investors found.
                      </span>
                    </div>
                  </td>
                </tr>
              ) : (
                data.items.map((investor) => (
                  <tr key={investor.id} className="hover:bg-[var(--mg-surface-hover)] transition-colors group">
                    <td className="whitespace-nowrap px-6 py-5">
                      <div className="flex items-center gap-3">
                        <div
                          className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]"
                          aria-hidden
                        >
                          <User className="h-5 w-5" />
                        </div>
                        <div className="min-w-0">
                          <div className="font-bold text-[var(--mg-text-primary)] group-hover:text-[var(--mg-accent-start)] transition-colors truncate">
                            {investor.fullName}
                          </div>
                          <div className="mt-0.5 flex items-center gap-1.5 text-sm text-[var(--mg-text-secondary)]">
                            <Mail className="h-3.5 w-3.5 shrink-0 opacity-60" aria-hidden />
                            <span className="truncate">{investor.email}</span>
                          </div>
                        </div>
                      </div>
                    </td>
                    <td className="whitespace-nowrap px-6 py-5 text-sm font-medium text-[var(--mg-text-secondary)] mg-data">
                      <span className="inline-flex items-center gap-1.5">
                        <Hash className="h-3.5 w-3.5 shrink-0 text-[var(--mg-text-muted)] opacity-70" aria-hidden />
                        {investor.identityNumber}
                      </span>
                    </td>
                    <td className="whitespace-nowrap px-6 py-5">
                      <span
                        className={`mg-badge ${investorStatusBadgeClassName(
                          normalizeInvestorStatusKey(investor.status),
                        )}`}
                      >
                        {formatStatus(investor.status)}
                      </span>
                    </td>
                    <td className="whitespace-nowrap px-6 py-5 text-right text-sm font-medium">
                      <Link
                        href={`/admin/investors/${investor.id}` as Route}
                        className="inline-flex items-center gap-1.5 text-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] transition-colors bg-[var(--mg-accent-start)]/10 hover:bg-[var(--mg-accent-start)] px-3 py-1.5 rounded-lg border border-[var(--mg-accent-start)]/20 text-sm font-medium"
                      >
                        Details
                        <ChevronRight className="h-4 w-4 shrink-0 opacity-90" aria-hidden />
                      </Link>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
        
        {data && data.totalCount > pageSize && (
          <div className="flex items-center justify-between border-t border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-6 py-4">
            <div className="text-sm text-[var(--mg-text-secondary)] font-medium">
              Showing <span className="text-[var(--mg-text-primary)]">{(page - 1) * pageSize + 1}</span> to <span className="text-[var(--mg-text-primary)]">{Math.min(page * pageSize, data.totalCount)}</span> of <span className="text-[var(--mg-text-primary)]">{data.totalCount}</span>
            </div>
            <div className="flex gap-2">
              <button
                type="button"
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                disabled={page === 1}
                className="mg-btn-secondary inline-flex items-center gap-1.5 py-1.5 px-4 text-xs disabled:opacity-30 disabled:cursor-not-allowed hover:bg-[var(--mg-surface-hover)]"
              >
                <ChevronLeft className="h-4 w-4 shrink-0" aria-hidden />
                Previous
              </button>
              <button
                type="button"
                onClick={() => setPage((p) => p + 1)}
                disabled={page * pageSize >= data.totalCount}
                className="mg-btn-secondary inline-flex items-center gap-1.5 py-1.5 px-4 text-xs disabled:opacity-30 disabled:cursor-not-allowed hover:bg-[var(--mg-surface-hover)]"
              >
                Next
                <ChevronRight className="h-4 w-4 shrink-0" aria-hidden />
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
