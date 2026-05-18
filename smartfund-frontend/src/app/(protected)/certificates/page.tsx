"use client";

import { useMemo, useState } from "react";
import { useTranslations } from "next-intl";
import { createIdempotencyKey } from "@/lib/idempotency";
import Link from "next/link";
import type { Route } from "next";
import {
  useInvestorCertificatePositionsAllFunds,
  useInvestorCertificateMovements,
  useSubmitInvestorCertificateRequest,
} from "@/features/investor/queries/use-investor-balances";
import type { CertificateMovementType } from "@/lib/api/investor-balances-types";
import { MoneyInput } from "@/components/money-input";
import { Briefcase, CirclePlus, TrendingUp, PieChart, Clock, FileText } from "lucide-react";

export default function CertificatesPage() {
  const t = useTranslations("Certificates");
  const tc = useTranslations("Common");
  
  // State for portfolio summary
  const [selectedFundId, setSelectedFundId] = useState<string>("all");
  
  // Fetch data
  const positionsAllQuery = useInvestorCertificatePositionsAllFunds();
  const recentMovementsQuery = useInvestorCertificateMovements({ page: 1, pageSize: 5 });
  const submitRequestMutation = useSubmitInvestorCertificateRequest();
  
  // Calculate portfolio summary
  const portfolioSummary = useMemo(() => {
    if (!positionsAllQuery.data || positionsAllQuery.data.length === 0) {
      return {
        totalUnits: 0,
        totalValue: 0,
        numberOfFunds: 0,
        averageOwnership: 0,
      };
    }
    
    let totalUnits = 0;
    let totalValue = 0; // Note: This would need NAV data for accurate valuation
    const numberOfFunds = positionsAllQuery.data.length;
    let totalOwnership = 0;
    
    positionsAllQuery.data.forEach(position => {
      totalUnits += position.unitsBalance;
      // TODO: Add NAV-based valuation when API is available
      totalValue += position.unitsBalance * 1000; // Placeholder
      totalOwnership += position.ownershipPercentage;
    });
    
    return {
      totalUnits,
      totalValue,
      numberOfFunds,
      averageOwnership: totalOwnership / numberOfFunds,
    };
  }, [positionsAllQuery.data]);
  
  // Quick request state
  const [quickRequestType, setQuickRequestType] = useState<CertificateMovementType>("Issuance");
  const [quickUnits, setQuickUnits] = useState("100");
  const [quickAmount, setQuickAmount] = useState("1000000");
  
  // Fund options for selector
  const fundOptions = useMemo(() => {
    const options = [{ id: "all", name: "All Funds" }];
    if (positionsAllQuery.data) {
      positionsAllQuery.data.forEach(position => {
        options.push({ id: position.fundId, name: position.fundId });
      });
    }
    return options;
  }, [positionsAllQuery.data]);

  return (
    <section className="space-y-8">
      {/* Header */}
      <div className="flex flex-col gap-2">
        <div className="flex items-center justify-between">
          <div>
            <h2 className="mg-heading-lg tracking-tight">{t("title")}</h2>
            <p className="text-sm text-[var(--mg-text-secondary)] mt-1">{t("subtitle")}</p>
          </div>
          <div className="flex items-center gap-3">
            <Link
              href={"/certificates/request" as Route}
              className="mg-btn-primary py-2.5 px-5 text-sm flex items-center gap-2"
            >
              <CirclePlus size={16} />
              {t("newInvestment")}
            </Link>
          </div>
        </div>
      </div>

      {/* Portfolio Summary Cards */}
      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-blue-500/10">
              <Briefcase className="w-5 h-5 text-blue-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("totalValue")}</p>
              <p className="mt-1 mg-heading-lg">
                {new Intl.NumberFormat("vi-VN", {
                  style: "currency",
                  currency: "VND",
                  maximumFractionDigits: 0,
                }).format(portfolioSummary.totalValue)}
              </p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("totalValueDesc")}</p>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-emerald-500/10">
              <TrendingUp className="w-5 h-5 text-emerald-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("totalUnits")}</p>
              <p className="mt-1 mg-heading-lg">
                {portfolioSummary.totalUnits.toLocaleString("en-US")}
              </p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("totalUnitsDesc")}</p>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-purple-500/10">
              <PieChart className="w-5 h-5 text-purple-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("numberOfFunds")}</p>
              <p className="mt-1 mg-heading-lg">{portfolioSummary.numberOfFunds}</p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("numberOfFundsDesc")}</p>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3">
            <div className="p-2 rounded-lg bg-amber-500/10">
              <Clock className="w-5 h-5 text-amber-400" />
            </div>
            <div>
              <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("avgOwnership")}</p>
              <p className="mt-1 mg-heading-lg">
                {portfolioSummary.averageOwnership.toFixed(2)}%
              </p>
            </div>
          </div>
          <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("avgOwnershipDesc")}</p>
        </div>
      </div>

      {/* Main Content Grid */}
      <div className="grid gap-6 lg:grid-cols-3">
        {/* Left Column: Quick Actions and Fund Selector */}
        <div className="space-y-6 lg:col-span-1">
          {/* Fund Selector */}
          <div className="mg-card">
            <h3 className="text-sm font-semibold text-[var(--mg-text-primary)] mb-4">{t("selectFund")}</h3>
            <select
              value={selectedFundId}
              onChange={(e) => setSelectedFundId(e.target.value)}
              className="w-full h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            >
              {fundOptions.map((fund) => (
                <option key={fund.id} value={fund.id}>
                  {fund.name}
                </option>
              ))}
            </select>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-3">{t("selectFundDesc")}</p>
          </div>

          {/* Quick Request */}
          <div className="mg-card">
            <h3 className="text-sm font-semibold text-[var(--mg-text-primary)] mb-4">{t("quickRequest")}</h3>
            <div className="space-y-3">
              <select
                value={quickRequestType}
                onChange={(e) => setQuickRequestType(e.target.value as CertificateMovementType)}
                className="w-full h-9 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
              >
                <option value="Issuance">{t("issuance")}</option>
                <option value="Redemption">{t("redemption")}</option>
              </select>
              <input
                value={quickUnits}
                onChange={(e) => setQuickUnits(e.target.value)}
                type="number"
                min="0"
                step="0.000001"
                placeholder={t("units")}
                className="w-full h-9 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
              />
              <MoneyInput
                value={quickAmount}
                onChange={setQuickAmount}
                allowDecimals={false}
                placeholder={t("amount")}
                className="w-full h-9 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
              />
              <button
                type="button"
                className="mg-btn-primary w-full h-9 text-sm"
                disabled={submitRequestMutation.isPending}
                onClick={() =>
                  submitRequestMutation.mutate({
                    type: quickRequestType,
                    fundId: selectedFundId === "all" ? "default-fund" : selectedFundId,
                    units: Number(quickUnits),
                    amount: Number(quickAmount),
                    currency: "VND",
                    idempotencyKey: createIdempotencyKey(),
                  })
                }
              >
                {submitRequestMutation.isPending ? t("submitting") : t("submitQuickRequest")}
              </button>
            </div>
            {submitRequestMutation.isSuccess && (
              <p className="mt-3 text-sm text-emerald-400">{t("requestSubmitted")}</p>
            )}
            {submitRequestMutation.isError && (
              <p className="mt-3 text-sm text-rose-400">{t("submitError")}</p>
            )}
          </div>

          {/* Quick Links */}
          <div className="mg-card">
            <h3 className="text-sm font-semibold text-[var(--mg-text-primary)] mb-4">{t("quickLinks")}</h3>
            <div className="space-y-2">
              <Link
                href={"/certificates/positions" as Route}
                className="flex items-center gap-3 p-3 rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-border-strong)] transition-colors"
              >
                <PieChart className="w-4 h-4" />
                <span className="text-sm">{t("viewPositions")}</span>
              </Link>
              <Link
                href={"/certificates/reports" as Route}
                className="flex items-center gap-3 p-3 rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-border-strong)] transition-colors"
              >
                <FileText className="w-4 h-4" />
                <span className="text-sm">{t("viewReports")}</span>
              </Link>
              <Link
                href="/balances"
                className="flex items-center gap-3 p-3 rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-border-strong)] transition-colors"
              >
                <Briefcase className="w-4 h-4" />
                <span className="text-sm">{t("viewBalances")}</span>
              </Link>
            </div>
          </div>
        </div>

        {/* Right Column: Recent Activity and Positions */}
        <div className="space-y-6 lg:col-span-2">
          {/* Recent Certificate Movements */}
          <div className="mg-card">
            <div className="flex items-center justify-between mb-4">
              <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("recentActivity")}</h3>
              <Link href="/balances" className="text-xs text-[var(--mg-accent-start)] hover:underline">
                {t("viewAll")}
              </Link>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[600px] text-sm">
                <thead>
                  <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                    <th className="py-2 pr-4">{t("type")}</th>
                    <th className="py-2 pr-4">{t("fund")}</th>
                    <th className="py-2 pr-4">{t("units")}</th>
                    <th className="py-2 pr-4">{t("amount")}</th>
                    <th className="py-2 pr-4">{t("date")}</th>
                  </tr>
                </thead>
                <tbody>
                  {recentMovementsQuery.isLoading && (
                    <tr>
                      <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                        {t("loading")}
                      </td>
                    </tr>
                  )}
                  {recentMovementsQuery.error && (
                    <tr>
                      <td colSpan={5} className="py-6 text-center text-rose-400">
                        {t("errorLoading")}
                      </td>
                    </tr>
                  )}
                  {!recentMovementsQuery.isLoading &&
                    !recentMovementsQuery.error &&
                    (recentMovementsQuery.data?.length ?? 0) === 0 && (
                      <tr>
                        <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                          {t("noActivity")}
                        </td>
                      </tr>
                    )}
                  {recentMovementsQuery.data?.map((movement) => (
                    <tr key={movement.movementId} className="border-b border-[var(--mg-border-ghost)]">
                      <td className="py-3 pr-4">
                        <span
                          className={`inline-flex items-center gap-1 px-2 py-1 rounded-full text-xs font-semibold ${
                            movement.type === "Issuance"
                              ? "bg-emerald-500/20 text-emerald-300 border border-emerald-500/30"
                              : "bg-amber-500/20 text-amber-300 border border-amber-500/30"
                          }`}
                        >
                          {movement.type === "Issuance" ? t("issuance") : t("redemption")}
                        </span>
                      </td>
                      <td className="py-3 pr-4 text-[var(--mg-text-primary)] font-mono text-xs">
                        {movement.fundId}
                      </td>
                      <td className="py-3 pr-4 text-[var(--mg-text-primary)]">
                        {movement.units.toLocaleString("en-US")}
                      </td>
                      <td className="py-3 pr-4 text-[var(--mg-text-primary)]">
                        {new Intl.NumberFormat("vi-VN", {
                          style: "currency",
                          currency: movement.currency,
                        }).format(movement.amount)}
                      </td>
                      <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">
                        {new Date(movement.occurredAtUtc).toLocaleDateString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          {/* Fund Positions Summary */}
          <div className="mg-card">
            <div className="flex items-center justify-between mb-4">
              <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("fundPositions")}</h3>
              <Link href={"/certificates/positions" as Route} className="text-xs text-[var(--mg-accent-start)] hover:underline">
                {t("viewDetails")}
              </Link>
            </div>
            <div className="space-y-4">
              {positionsAllQuery.isLoading && (
                <div className="py-6 text-center text-[var(--mg-text-muted)]">{t("loading")}</div>
              )}
              {positionsAllQuery.error && (
                <div className="py-6 text-center text-rose-400">{t("errorLoading")}</div>
              )}
              {!positionsAllQuery.isLoading &&
                !positionsAllQuery.error &&
                (positionsAllQuery.data?.length ?? 0) === 0 && (
                  <div className="py-6 text-center text-[var(--mg-text-muted)]">{t("noPositions")}</div>
                )}
              {positionsAllQuery.data?.slice(0, 3).map((position) => (
                <div
                  key={position.fundId}
                  className="flex items-center justify-between p-3 rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-border-strong)] transition-colors"
                >
                  <div>
                    <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{position.fundId}</p>
                    <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
                      {t("unitsOwned")}: {position.unitsBalance.toLocaleString("en-US")}
                    </p>
                  </div>
                  <div className="text-right">
                    <p className="text-sm font-semibold text-[var(--mg-text-primary)]">
                      {position.ownershipPercentage.toFixed(2)}%
                    </p>
                    <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
                      {t("ownership")}
                    </p>
                  </div>
                </div>
              ))}
            </div>
          </div>

          {/* Pending Requests (Placeholder - will be implemented in Phase 3) */}
          <div className="mg-card">
            <div className="flex items-center justify-between mb-4">
              <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("pendingRequests")}</h3>
              <span className="text-xs text-[var(--mg-text-muted)]">{t("comingSoon")}</span>
            </div>
            <div className="p-6 text-center border border-dashed border-[var(--mg-border)] rounded-lg">
              <Clock className="w-8 h-8 text-[var(--mg-text-muted)] mx-auto mb-2" />
              <p className="text-sm text-[var(--mg-text-secondary)]">
                {t("requestTrackingDesc")}
              </p>
              <p className="text-xs text-[var(--mg-text-muted)] mt-2">
                {t("availableSoon")}
              </p>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
