"use client";

import * as React from "react";
import { useQueries } from "@tanstack/react-query";
import Link from "next/link";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import { Search, Wallet, Users, ChevronRight, Calendar, Loader2 } from "lucide-react";
import { PageHeader } from "@/components/layout/page-header";
import { useAdminInvestors } from "@/features/admin/queries/use-admin-investors";
import { getAdminInvestorWalletSummary } from "@/lib/api/admin/wallets";
import type { InvestorWalletSummary } from "@/lib/api/investor-balances-types";
import { useTranslations } from "next-intl";

export default function AdminWalletsPage() {
  const t = useTranslations("AdminWallets");
  const tc = useTranslations("Common");
  const [search, setSearch] = React.useState("");
  const [page, setPage] = React.useState(1);
  const pageSize = 10;
  const deferredSearch = React.useDeferredValue(search.trim());
  const { data: session } = useSession();

  const investorsQuery = useAdminInvestors({
    filter: deferredSearch || undefined,
    skipCount: (page - 1) * pageSize,
    maxResultCount: pageSize,
    sorting: "CreationTime desc",
  });

  const walletSummaries = useQueries({
    queries:
      investorsQuery.data?.items?.map((investor) => ({
        queryKey: ["adminInvestorWalletSummary", investor.userId],
        queryFn: async () =>
          getAdminInvestorWalletSummary(session?.accessToken as string, investor.userId),
        enabled: !!session?.accessToken && !!investor.userId,
      })) ?? [],
  });

  React.useEffect(() => {
    setPage(1);
  }, [deferredSearch]);

  return (
    <div className="space-y-8">
      <PageHeader
        title={t("title")}
        description={t("description")}
        action={
          <Link
            href={"/admin/investors" as Route}
            className="mg-btn-secondary inline-flex items-center gap-2 py-2.5 px-5 text-sm"
          >
            <Users className="h-4 w-4" aria-hidden />
            {t("investorList")}
          </Link>
        }
      />

      <div className="flex flex-col gap-4 rounded-2xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-5 md:flex-row md:items-end md:justify-between">
        <div className="relative w-full max-w-xl">
          <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
            <Search className="h-4 w-4 text-[var(--mg-text-muted)]" />
          </div>
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="block w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] py-2.5 pl-11 pr-4 text-sm text-[var(--mg-text-primary)] placeholder-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all"
            placeholder={t("searchPlaceholder")}
          />
        </div>
        <div className="inline-flex items-center gap-2 text-xs font-semibold uppercase tracking-widest text-[var(--mg-text-muted)] bg-[var(--mg-bg-subtle)] px-3 py-2 rounded-lg border border-[var(--mg-border-ghost)]">
          <Wallet className="h-4 w-4 text-[var(--mg-accent-start)]" aria-hidden />
          {t("investorCount", { count: investorsQuery.data?.totalCount ?? 0 })}
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
            <thead className="bg-[var(--mg-bg-subtle)]">
              <tr>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colInvestor")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colBalance")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colWalletCurrencies")}</th>
                <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colLastActivity")}</th>
                <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">{t("colActions")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
              {investorsQuery.isLoading ? (
                <tr>
                  <td colSpan={5} className="px-6 py-20 text-center">
                    <div className="flex flex-col items-center gap-3">
                      <Loader2 className="h-8 w-8 animate-spin text-[var(--mg-accent-start)]" />
                      <span className="text-sm text-[var(--mg-text-muted)]">{t("loading")}</span>
                    </div>
                  </td>
                </tr>
              ) : !investorsQuery.data?.items?.length ? (
                <tr>
                  <td colSpan={5} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)]">
                    {t("emptySearch")}
                  </td>
                </tr>
              ) : (
                investorsQuery.data.items.map((investor, index) => {
                  const summaryQuery = walletSummaries[index];
                  const summary = summaryQuery?.data as InvestorWalletSummary | undefined;
                  const balanceLabel = summary
                    ? new Intl.NumberFormat("vi-VN", {
                        style: "currency",
                        currency: summary.balances[0]?.currency ?? "VND",
                        maximumFractionDigits: 0,
                      }).format(summary.totalBalance)
                    : tc("loading");

                  return (
                    <tr key={investor.id} className="hover:bg-[var(--mg-surface-hover)] transition-colors">
                      <td className="px-6 py-5">
                        <div className="flex items-center gap-3">
                          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)] border border-[var(--mg-accent-start)]/20">
                            <Users className="h-5 w-5" aria-hidden />
                          </div>
                          <div className="min-w-0">
                            <div className="truncate font-bold text-[var(--mg-text-primary)]">{investor.fullName}</div>
                            <div className="truncate text-sm text-[var(--mg-text-secondary)]">
                              {investor.email} · {investor.identityNumber}
                            </div>
                          </div>
                        </div>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap text-sm font-bold text-[var(--mg-text-primary)]">{balanceLabel}</td>
                      <td className="px-6 py-5">
                        <div className="flex flex-wrap gap-2">
                          {summary?.balances?.length ? (
                            summary.balances.map((item) => (
                              <span
                                key={item.currency}
                                className="mg-badge bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)] border-[var(--mg-border)]"
                              >
                                {item.currency}:{" "}
                                {new Intl.NumberFormat("vi-VN", {
                                  maximumFractionDigits: 0,
                                }).format(item.balance)}
                              </span>
                            ))
                          ) : (
                            <span className="text-sm text-[var(--mg-text-muted)]">{t("noWalletRows")}</span>
                          )}
                        </div>
                      </td>
                      <td className="px-6 py-5 whitespace-nowrap text-sm text-[var(--mg-text-secondary)]">
                        {summary?.lastTransactionAtUtc ? (
                          <span className="inline-flex items-center gap-2">
                            <Calendar className="h-4 w-4 text-[var(--mg-text-muted)]" aria-hidden />
                            {new Date(summary.lastTransactionAtUtc).toLocaleString()}
                          </span>
                        ) : (
                          t("noTransactions")
                        )}
                      </td>
                      <td className="px-6 py-5 text-right">
                        <Link
                          href={`/admin/investors/${investor.id}` as Route}
                          className="inline-flex items-center gap-1.5 rounded-lg border border-[var(--mg-accent-start)]/20 bg-[var(--mg-accent-start)]/10 px-3 py-1.5 text-sm font-medium text-[var(--mg-accent-start)] hover:bg-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] transition-colors"
                        >
                          {t("open")}
                          <ChevronRight className="h-4 w-4" aria-hidden />
                        </Link>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        {investorsQuery.data && investorsQuery.data.totalCount > pageSize && (
          <div className="flex items-center justify-between border-t border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-6 py-4">
            <div className="text-sm text-[var(--mg-text-secondary)]">
              Showing {(page - 1) * pageSize + 1} to {Math.min(page * pageSize, investorsQuery.data.totalCount)} of{" "}
              {investorsQuery.data.totalCount}
            </div>
            <div className="flex gap-2">
              <button
                type="button"
                onClick={() => setPage((current) => Math.max(1, current - 1))}
                disabled={page === 1}
                className="mg-btn-secondary px-4 py-1.5 text-xs disabled:cursor-not-allowed disabled:opacity-40"
              >
                {tc("prev")}
              </button>
              <button
                type="button"
                onClick={() => setPage((current) => current + 1)}
                disabled={page * pageSize >= investorsQuery.data.totalCount}
                className="mg-btn-secondary px-4 py-1.5 text-xs disabled:cursor-not-allowed disabled:opacity-40"
              >
                {tc("next")}
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
