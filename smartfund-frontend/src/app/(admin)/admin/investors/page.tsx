"use client";

import { useAdminInvestors } from "@/features/admin/queries/use-admin-investors";
import { useState } from "react";
import { PageHeader } from "@/components/layout/page-header";
import Link from "next/link";
import type { Route } from "next";
import { Search } from "lucide-react";
import { useTranslations } from "next-intl";

export default function AdminInvestorsPage() {
  const t = useTranslations('Investor');
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const getStatusLabel = (status: string) => t(`status.${status}`);
  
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
            className="mg-btn-primary py-2.5 px-5 text-sm"
          >
            {t('createInvestor')}
          </Link>
        }
      />

      <div className="flex items-center justify-between bg-white/5 p-4 rounded-2xl border border-white/5">
        <div className="relative w-full max-w-sm">
          <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
            <Search className="h-4 w-4 text-[var(--mg-text-muted)]" />
          </div>
          <input
            type="text"
            className="block w-full rounded-xl border border-white/10 bg-black/20 py-2.5 pl-11 pr-4 text-sm text-white placeholder-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all"
            placeholder={t('searchPlaceholder')}
          />
        </div>
        <div className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-widest bg-white/5 px-3 py-1.5 rounded-lg border border-white/5">
          {t('totalCount', { count: data?.totalCount ?? 0 })}
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-white/5">
            <thead className="bg-white/[0.02]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t('columns.nameAndEmail')}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t('columns.identityNumber')}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t('columns.status')}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t('columns.actions')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-white/5 bg-transparent">
              {isLoading ? (
                <tr>
                  <td colSpan={4} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
                      <span className="text-sm text-[var(--mg-text-muted)] font-medium">Loading investors...</span>
                    </div>
                  </td>
                </tr>
              ) : (!data?.items || data.items.length === 0) ? (
                <tr>
                  <td colSpan={4} className="px-6 py-20 text-center">
                    <span className="text-sm text-[var(--mg-text-muted)] font-medium">No investors found.</span>
                  </td>
                </tr>
              ) : (
                data.items.map((investor) => (
                  <tr key={investor.id} className="hover:bg-white/[0.03] transition-colors group">
                    <td className="whitespace-nowrap px-6 py-5">
                      <div className="flex items-center">
                        <div>
                          <div className="font-bold text-white group-hover:text-[var(--mg-accent-start)] transition-colors">{investor.fullName}</div>
                          <div className="text-sm text-[var(--mg-text-secondary)] mt-0.5">{investor.email}</div>
                        </div>
                      </div>
                    </td>
                    <td className="whitespace-nowrap px-6 py-5 text-sm font-medium text-[var(--mg-text-secondary)] mg-data">
                      {investor.identityNumber}
                    </td>
                    <td className="whitespace-nowrap px-6 py-5">
                      <span className={`mg-badge ${
                        investor.status === "Active" ? "mg-badge-success" :
                        investor.status === "Pending" ? "mg-badge-accent opacity-80" :
                        "bg-white/5 text-[var(--mg-text-muted)] border border-white/10"
                      }`}>
                        {getStatusLabel(investor.status)}
                      </span>
                    </td>
                    <td className="whitespace-nowrap px-6 py-5 text-right text-sm font-medium">
                      <Link
                        href={`/admin/investors/${investor.id}` as Route}
                        className="text-[var(--mg-accent-start)] hover:text-white transition-colors bg-[var(--mg-accent-start)]/10 hover:bg-[var(--mg-accent-start)] px-3 py-1.5 rounded-lg border border-[var(--mg-accent-start)]/20"
                      >
                        Details
                      </Link>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
        
        {data && data.totalCount > pageSize && (
          <div className="flex items-center justify-between border-t border-white/5 bg-white/[0.01] px-6 py-4">
            <div className="text-sm text-[var(--mg-text-secondary)] font-medium">
              Showing <span className="text-white">{(page - 1) * pageSize + 1}</span> to <span className="text-white">{Math.min(page * pageSize, data.totalCount)}</span> of <span className="text-white">{data.totalCount}</span>
            </div>
            <div className="flex gap-2">
              <button
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                disabled={page === 1}
                className="mg-btn-secondary py-1.5 px-4 text-xs disabled:opacity-30 disabled:cursor-not-allowed hover:bg-white/10"
              >
                Previous
              </button>
              <button
                onClick={() => setPage((p) => p + 1)}
                disabled={page * pageSize >= data.totalCount}
                className="mg-btn-secondary py-1.5 px-4 text-xs disabled:opacity-30 disabled:cursor-not-allowed hover:bg-white/10"
              >
                Next
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
