"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { useInvestorCertificateMovements } from "@/features/investor/queries/use-investor-balances";
import { resolveFundCode } from "@/features/investor/utils/fund-name";

interface RecentTransactionsProps {
  limit?: number;
}

function SkeletonRow() {
  return (
    <tr>
      {[80, 60, 70, 80, 90].map((w, i) => (
        <td key={i} className="px-4 py-3">
          <div className="h-3 rounded bg-[var(--mg-border)] animate-pulse" style={{ width: w }} />
        </td>
      ))}
    </tr>
  );
}

export function RecentTransactions({ limit = 8 }: RecentTransactionsProps) {
  const t = useTranslations("Dashboard");
  const { data: movements, isPending, error } = useInvestorCertificateMovements({ page: 1, pageSize: limit });

  return (
    <div className="mg-card overflow-hidden h-full flex flex-col">
      <div className="px-5 py-4 border-b border-[var(--mg-border-ghost)] flex items-center justify-between gap-4">
        <div>
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("transactions.title")}</h3>
          <p className="text-xs text-[var(--mg-text-muted)] mt-0.5">{t("transactions.subtitle")}</p>
        </div>
        <Link href="/balances" className="text-[10px] text-[var(--mg-accent-start)] hover:underline shrink-0">
          {t("transactions.viewAll")} →
        </Link>
      </div>

      <div className="flex-1 overflow-x-auto">
        <table className="min-w-full text-xs">
          <thead>
            <tr className="border-b border-[var(--mg-border-ghost)]">
              {[t("transactions.colType"), t("transactions.colFund"), t("transactions.colUnits"), t("transactions.colAmount"), t("transactions.colDate")].map((col, i) => (
                <th
                  key={col}
                  className="px-4 py-3 text-[10px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]"
                  style={{ textAlign: i === 0 || i === 1 ? "left" : "right" }}
                >
                  {col}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-[var(--mg-border-ghost)]">
            {isPending && [0, 1, 2, 3].map((i) => <SkeletonRow key={i} />)}

            {error && (
              <tr>
                <td colSpan={5} className="px-4 py-6 text-center text-xs text-[var(--mg-danger)]">
                  {t("transactions.error")}
                </td>
              </tr>
            )}

            {!isPending && !error && (movements ?? []).length === 0 && (
              <tr>
                <td colSpan={5} className="px-4 py-10 text-center">
                  <div className="flex flex-col items-center gap-2">
                    <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="var(--mg-text-muted)" strokeWidth="1.5">
                      <rect x="2" y="3" width="20" height="14" rx="2" /><path d="M8 21h8" /><path d="M12 17v4" />
                    </svg>
                    <p className="text-xs text-[var(--mg-text-muted)]">{t("transactions.empty")}</p>
                    <p className="text-[10px] text-[var(--mg-text-muted)]">{t("transactions.emptyHint")}</p>
                  </div>
                </td>
              </tr>
            )}

            {!isPending && !error && (movements ?? []).map((m) => {
              const isIssuance = m.type === "Issuance";
              const occurredAt = new Date(m.occurredAtUtc);

              return (
                <tr key={m.movementId} className="hover:bg-[var(--mg-surface-hover)] transition-colors">
                  <td className="px-4 py-3 text-left">
                    <span
                      className={`mg-badge text-[9px] px-2 py-0.5 ${
                        isIssuance
                          ? "mg-badge-success"
                          : "border border-[var(--mg-border)] text-[var(--mg-text-secondary)]"
                      }`}
                    >
                      {isIssuance ? t("transactions.typeIssuance") : t("transactions.typeRedemption")}
                    </span>
                  </td>

                  <td className="px-4 py-3 text-left">
                    <span className="mg-badge text-[9px] px-2 py-0.5 font-mono">
                      {resolveFundCode(m.fundId)}
                    </span>
                  </td>

                  <td className="px-4 py-3 text-right">
                    <span className={`mg-data font-semibold ${isIssuance ? "text-[var(--mg-success)]" : "text-[var(--mg-danger)]"}`}>
                      {isIssuance ? "+" : "-"}{m.units.toLocaleString(undefined, { maximumFractionDigits: 4 })}
                    </span>
                  </td>

                  <td className="px-4 py-3 text-right">
                    <span className="mg-data text-[var(--mg-text-primary)]">
                      {m.amount.toLocaleString(undefined, { maximumFractionDigits: 2 })}
                      <span className="text-[var(--mg-text-muted)] ml-1">{m.currency}</span>
                    </span>
                  </td>

                  <td className="px-4 py-3 text-right" title={occurredAt.toISOString()}>
                    <span className="text-[var(--mg-text-muted)]">
                      {occurredAt.toLocaleDateString()}
                    </span>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
