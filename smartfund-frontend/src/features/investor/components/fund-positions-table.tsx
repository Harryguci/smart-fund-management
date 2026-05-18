"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { useInvestorCertificatePositionsAllFunds } from "@/features/investor/queries/use-investor-balances";
import { resolveFundCode, resolveFundName } from "@/features/investor/utils/fund-name";

function SkeletonRow() {
  return (
    <tr>
      {[1, 2, 3, 4, 5].map((i) => (
        <td key={i} className="px-4 py-3">
          <div className="h-3 rounded bg-[var(--mg-border)] animate-pulse" style={{ width: i === 1 ? "8rem" : i === 5 ? "4rem" : "5rem" }} />
        </td>
      ))}
    </tr>
  );
}

export function FundPositionsTable() {
  const t = useTranslations("Dashboard");
  const { data: positions, isLoading, error } = useInvestorCertificatePositionsAllFunds();

  const activePositions = (positions ?? []).filter((p) => p.unitsBalance > 0);

  return (
    <div className="mg-card overflow-hidden">
      <div className="px-5 py-4 border-b border-[var(--mg-border-ghost)]">
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("positionsTable.title")}</h3>
        <p className="text-xs text-[var(--mg-text-muted)] mt-0.5">{t("positionsTable.subtitle")}</p>
      </div>

      <div className="overflow-x-auto">
        <table className="min-w-full text-xs">
          <thead>
            <tr className="border-b border-[var(--mg-border-ghost)]">
              {[t("positionsTable.colFund"), t("positionsTable.colUnits"), t("positionsTable.colOwnership"), t("positionsTable.colUpdated"), t("positionsTable.colAction")].map((col, i) => (
                <th
                  key={col}
                  className="px-4 py-3 text-[10px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]"
                  style={{ textAlign: i === 0 ? "left" : i === 4 ? "right" : "right" }}
                >
                  {col}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-[var(--mg-border-ghost)]">
            {isLoading && [0, 1, 2].map((i) => <SkeletonRow key={i} />)}

            {error && (
              <tr>
                <td colSpan={5} className="px-4 py-6 text-center text-xs text-[var(--mg-danger)]">
                  {t("positionsTable.error")}
                </td>
              </tr>
            )}

            {!isLoading && !error && activePositions.length === 0 && (
              <tr>
                <td colSpan={5} className="px-4 py-8 text-center">
                  <p className="text-xs text-[var(--mg-text-muted)]">{t("positionsTable.empty")}</p>
                  <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
                    {t("positionsTable.emptyHint")}{" "}
                    <Link href="/balances" className="text-[var(--mg-accent-start)] hover:underline">
                      {t("subscribe")}
                    </Link>
                  </p>
                </td>
              </tr>
            )}

            {!isLoading && !error && activePositions.map((pos) => {
              const fundName = resolveFundName(pos.fundId);
              const fundCode = resolveFundCode(pos.fundId);
              const updatedDate = new Date(pos.updatedAtUtc);
              const isRecent = Date.now() - updatedDate.getTime() < 7 * 24 * 60 * 60 * 1000;

              return (
                <tr
                  key={pos.fundId}
                  className="hover:bg-[var(--mg-surface-hover)] transition-colors"
                >
                  <td className="px-4 py-3 text-left">
                    <div className="flex flex-col gap-0.5">
                      <span className="font-semibold text-[var(--mg-text-primary)]">{fundName}</span>
                      <span className="mg-badge text-[9px] self-start px-1.5 py-0.5">{fundCode}</span>
                    </div>
                  </td>

                  <td className="px-4 py-3 text-right">
                    <span className="mg-data font-semibold text-[var(--mg-text-primary)]">
                      {pos.unitsBalance.toLocaleString(undefined, { maximumFractionDigits: 4 })}
                    </span>
                  </td>

                  <td className="px-4 py-3 text-right">
                    <div className="flex flex-col items-end gap-1">
                      <span className="mg-data font-semibold text-[var(--mg-text-primary)]">
                        {pos.ownershipPercentage.toFixed(4)}%
                      </span>
                      <div className="w-20 h-1.5 rounded-full bg-[var(--mg-border)] overflow-hidden">
                        <div
                          className="h-full rounded-full"
                          style={{
                            width: `${Math.min(pos.ownershipPercentage, 100)}%`,
                            background: "var(--mg-accent-start)",
                          }}
                        />
                      </div>
                    </div>
                  </td>

                  <td className="px-4 py-3 text-right">
                    <div className="flex flex-col items-end gap-0.5">
                      <span className="text-[var(--mg-text-secondary)]">
                        {updatedDate.toLocaleDateString()}
                      </span>
                      {isRecent && <span className="text-[9px] text-[var(--mg-success)]">● {t("positionsTable.recent")}</span>}
                    </div>
                  </td>

                  <td className="px-4 py-3 text-right">
                    <Link
                      href="/balances"
                      className="mg-btn-secondary text-[10px] px-3 py-1.5 inline-flex items-center gap-1"
                    >
                      {t("positionsTable.actionInvest")}
                    </Link>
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
