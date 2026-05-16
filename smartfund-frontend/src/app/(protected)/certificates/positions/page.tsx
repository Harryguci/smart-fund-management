"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import Link from "next/link";
import type { Route } from "next";
import { useInvestorCertificatePositionsAllFunds } from "@/features/investor/queries/use-investor-balances";
import { ArrowLeft, PieChart, TrendingUp, BarChart3 } from "lucide-react";

export default function PositionsPage() {
  const t = useTranslations("Certificates");
  const tc = useTranslations("Common");
  
  const [selectedFund, setSelectedFund] = useState<string>("all");
  
  const positionsQuery = useInvestorCertificatePositionsAllFunds();
  
  // Calculate summary statistics
  const totalUnits = positionsQuery.data?.reduce((sum, pos) => sum + pos.unitsBalance, 0) || 0;
  const numberOfFunds = positionsQuery.data?.length || 0;
  const averageOwnership = positionsQuery.data?.reduce((sum, pos) => sum + pos.ownershipPercentage, 0) || 0 / Math.max(numberOfFunds, 1);
  
  // Filter positions based on selection
  const filteredPositions = positionsQuery.data?.filter(pos => 
    selectedFund === "all" || pos.fundId === selectedFund
  ) || [];
  
  return (
    <section className="space-y-8">
      {/* Header */}
      <div className="flex flex-col gap-2">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-3">
            <Link
              href={"/certificates" as Route}
              className="p-2 rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-border-strong)] transition-colors"
            >
              <ArrowLeft className="w-4 h-4" />
            </Link>
            <div>
              <h2 className="mg-heading-lg tracking-tight">{t("positionsTitle")}</h2>
              <p className="text-sm text-[var(--mg-text-secondary)] mt-1">{t("positionsSubtitle")}</p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <select
              value={selectedFund}
              onChange={(e) => setSelectedFund(e.target.value)}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] min-w-[150px]"
            >
              <option value="all">{t("allFunds")}</option>
              {positionsQuery.data?.map(pos => (
                <option key={pos.fundId} value={pos.fundId}>{pos.fundId}</option>
              ))}
            </select>
          </div>
        </div>
      </div>

      {/* Summary Cards */}
      <div className="grid gap-4 md:grid-cols-3">
        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-blue-500/10">
              <PieChart className="w-5 h-5 text-blue-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("totalUnits")}</p>
              <p className="mt-1 mg-heading-lg">{totalUnits.toLocaleString("en-US")}</p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("totalUnitsDesc")}</p>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-emerald-500/10">
              <TrendingUp className="w-5 h-5 text-emerald-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("numberOfFunds")}</p>
              <p className="mt-1 mg-heading-lg">{numberOfFunds}</p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("numberOfFundsDesc")}</p>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-purple-500/10">
              <BarChart3 className="w-5 h-5 text-purple-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("avgOwnership")}</p>
              <p className="mt-1 mg-heading-lg">{averageOwnership.toFixed(2)}%</p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("avgOwnershipDesc")}</p>
        </div>
      </div>

      {/* Positions Table */}
      <div className="mg-card">
        <div className="flex items-center justify-between mb-6">
          <h3 className="mg-heading">{t("fundPositions")}</h3>
          <span className="text-sm text-[var(--mg-text-secondary)]">
            {t("showing")} {filteredPositions.length} {t("of")} {positionsQuery.data?.length || 0} {t("funds")}
          </span>
        </div>
        
        <div className="overflow-x-auto">
          <table className="w-full min-w-[800px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                <th className="py-3 pr-4">{t("fund")}</th>
                <th className="py-3 pr-4">{t("units")}</th>
                <th className="py-3 pr-4">{t("totalFundUnits")}</th>
                <th className="py-3 pr-4">{t("ownership")}</th>
                <th className="py-3 pr-4">{t("lastUpdated")}</th>
                <th className="py-3 pr-4">{t("actions")}</th>
              </tr>
            </thead>
            <tbody>
              {positionsQuery.isLoading && (
                <tr>
                  <td colSpan={6} className="py-8 text-center text-[var(--mg-text-muted)]">
                    <div className="inline-block animate-spin rounded-full h-6 w-6 border-2 border-[var(--mg-accent-start)] border-t-transparent mr-2"></div>
                    {t("loading")}
                  </td>
                </tr>
              )}
              {positionsQuery.error && (
                <tr>
                  <td colSpan={6} className="py-8 text-center text-rose-400">
                    {t("errorLoading")}
                  </td>
                </tr>
              )}
              {!positionsQuery.isLoading &&
                !positionsQuery.error &&
                filteredPositions.length === 0 && (
                  <tr>
                    <td colSpan={6} className="py-8 text-center text-[var(--mg-text-muted)]">
                      {t("noPositions")}
                    </td>
                  </tr>
                )}
              {filteredPositions.map((position) => (
                <tr key={position.fundId} className="border-b border-[var(--mg-border-ghost)] hover:bg-[var(--mg-surface-hover)] transition-colors">
                  <td className="py-4 pr-4">
                    <div>
                      <p className="font-semibold text-[var(--mg-text-primary)]">{position.fundId}</p>
                      <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
                        {t("fundId")}: {position.fundId}
                      </p>
                    </div>
                  </td>
                  <td className="py-4 pr-4">
                    <p className="text-[var(--mg-text-primary)] font-semibold">
                      {position.unitsBalance.toLocaleString("en-US")}
                    </p>
                    <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
                      {t("yourUnits")}
                    </p>
                  </td>
                  <td className="py-4 pr-4">
                    <p className="text-[var(--mg-text-primary)]">
                      {position.totalFundUnitsOutstanding.toLocaleString("en-US")}
                    </p>
                    <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
                      {t("totalOutstanding")}
                    </p>
                  </td>
                  <td className="py-4 pr-4">
                    <div className="flex items-center gap-2">
                      <div className="w-24 h-2 rounded-full bg-[var(--mg-border)] overflow-hidden">
                        <div
                          className="h-full bg-[var(--mg-accent-start)] rounded-full"
                          style={{ width: `${Math.min(position.ownershipPercentage, 100)}%` }}
                        />
                      </div>
                      <span className="text-[var(--mg-text-primary)] font-semibold whitespace-nowrap">
                        {position.ownershipPercentage.toFixed(2)}%
                      </span>
                    </div>
                  </td>
                  <td className="py-4 pr-4 text-[var(--mg-text-secondary)]">
                    {new Date(position.updatedAtUtc).toLocaleDateString()}
                    <br />
                    <span className="text-xs">
                      {new Date(position.updatedAtUtc).toLocaleTimeString()}
                    </span>
                  </td>
                  <td className="py-4 pr-4">
                    <div className="flex gap-2">
                      <Link
                        href={`/certificates/request?fundId=${position.fundId}` as Route}
                        className="text-xs text-[var(--mg-accent-start)] hover:underline"
                      >
                        {t("invest")}
                      </Link>
                      <span className="text-xs text-[var(--mg-text-muted)]">|</span>
                      <Link
                        href={`/balances?fundId=${position.fundId}` as Route}
                        className="text-xs text-[var(--mg-text-secondary)] hover:text-[var(--mg-accent-start)] hover:underline"
                      >
                        {t("viewActivity")}
                      </Link>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        
        {filteredPositions.length > 0 && (
          <div className="mt-6 pt-6 border-t border-[var(--mg-border)]">
            <div className="flex items-center justify-between">
              <p className="text-sm text-[var(--mg-text-secondary)]">
                {t("note")}: {t("positionsNote")}
              </p>
              <button
                onClick={() => window.print()}
                className="text-xs text-[var(--mg-text-secondary)] hover:text-[var(--mg-accent-start)] hover:underline"
              >
                {t("printStatement")}
              </button>
            </div>
          </div>
        )}
      </div>

      {/* Insights Section */}
      <div className="mg-card">
        <h3 className="mg-heading mb-6">{t("portfolioInsights")}</h3>
        <div className="grid gap-6 md:grid-cols-2">
          <div className="p-4 rounded-lg border border-[var(--mg-border)]">
            <h4 className="text-sm font-semibold text-[var(--mg-text-primary)] mb-3">{t("diversification")}</h4>
            <p className="text-sm text-[var(--mg-text-secondary)] mb-4">
              {numberOfFunds > 1 ? t("diversificationGood") : t("diversificationNeedsWork")}
            </p>
            <div className="flex items-center justify-between">
              <span className="text-xs text-[var(--mg-text-muted)]">{t("recommendation")}</span>
              <span className="text-xs text-emerald-400 font-semibold">
                {numberOfFunds >= 3 ? t("wellDiversified") : t("considerMoreFunds")}
              </span>
            </div>
          </div>
          <div className="p-4 rounded-lg border border-[var(--mg-border)]">
            <h4 className="text-sm font-semibold text-[var(--mg-text-primary)] mb-3">{t("concentration")}</h4>
            <p className="text-sm text-[var(--mg-text-secondary)] mb-4">
              {averageOwnership > 10 ? t("highConcentration") : t("balancedConcentration")}
            </p>
            <div className="flex items-center justify-between">
              <span className="text-xs text-[var(--mg-text-muted)]">{t("riskLevel")}</span>
              <span className={`text-xs font-semibold ${
                averageOwnership > 15 ? "text-rose-400" : 
                averageOwnership > 5 ? "text-amber-400" : 
                "text-emerald-400"
              }`}>
                {averageOwnership > 15 ? t("highRisk") : 
                 averageOwnership > 5 ? t("mediumRisk") : 
                 t("lowRisk")}
              </span>
            </div>
          </div>
        </div>
      </div>

      {/* Actions */}
      <div className="flex flex-col sm:flex-row gap-3">
        <Link
          href={"/certificates/request" as Route}
          className="mg-btn-primary py-3 px-6 text-sm flex-1 text-center"
        >
          {t("newInvestment")}
        </Link>
        <Link
          href={"/balances" as Route}
          className="mg-btn-secondary py-3 px-6 text-sm flex-1 text-center"
        >
          {t("viewTransactionHistory")}
        </Link>
        <button
          onClick={() => alert(t("exportComingSoon"))}
          className="mg-btn-secondary py-3 px-6 text-sm flex-1 text-center"
        >
          {t("exportPositions")}
        </button>
      </div>
    </section>
  );
}