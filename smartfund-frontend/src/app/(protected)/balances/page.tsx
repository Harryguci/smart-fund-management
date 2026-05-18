"use client";

import { useMemo, useState } from "react";
import { useTranslations } from "next-intl";
import { createIdempotencyKey } from "@/lib/idempotency";
import {
  useInvestorCertificateMovements,
  useInvestorCertificatePosition,
  useInvestorCertificatePositionsAllFunds,
  useInvestorWalletSummary,
  useInvestorWalletTransactions,
  useSubmitInvestorCertificateRequest,
} from "@/features/investor/queries/use-investor-balances";
import { useMyDeposits } from "@/features/payment/queries/use-payment-queries";
import type { CertificateMovementType } from "@/lib/api/investor-balances-types";
import { PaymentStatus } from "@/lib/api/payment-types";
import Link from "next/link";
import { MoneyInput } from "@/components/money-input";
import { PageHeader } from "@/components/layout/page-header";

const DEFAULT_PAGE_SIZE = 10;

export default function BalancesPage() {
  const t = useTranslations("Balances");
  const tc = useTranslations("Common");
  const [currency, setCurrency] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [page, setPage] = useState(1);

  const filters = useMemo(
    () => ({
      currency: currency || undefined,
      fromDate: fromDate || undefined,
      toDate: toDate || undefined,
      page,
      pageSize: DEFAULT_PAGE_SIZE,
    }),
    [currency, fromDate, toDate, page]
  );

  const summaryQuery = useInvestorWalletSummary();
  const transactionsQuery = useInvestorWalletTransactions(filters);
  const depositsQuery = useMyDeposits({ page: 1, pageSize: 8 });
  const [certificateFundId, setCertificateFundId] = useState("default-fund");
  const positionsAllQuery = useInvestorCertificatePositionsAllFunds();
  const fundOptions = useMemo(() => {
    const ids = new Set<string>(["default-fund"]);
    positionsAllQuery.data?.forEach((p) => ids.add(p.fundId));
    return Array.from(ids).sort();
  }, [positionsAllQuery.data]);

  const certificatePositionQuery = useInvestorCertificatePosition(certificateFundId);
  const certificateMovementsQuery = useInvestorCertificateMovements({ fundId: certificateFundId, page: 1, pageSize: 8 });
  const submitRequestMutation = useSubmitInvestorCertificateRequest();
  const [requestType, setRequestType] = useState<CertificateMovementType>("Issuance");
  const [certificateUnits, setCertificateUnits] = useState("10");
  const [certificateAmount, setCertificateAmount] = useState("1000000");
  const [referenceId, setReferenceId] = useState("");
  const [requestNote, setRequestNote] = useState("");
  const totalPages = Math.max(1, Math.ceil((transactionsQuery.data?.total ?? 0) / DEFAULT_PAGE_SIZE));

  const statusClasses: Record<PaymentStatus, string> = {
    [PaymentStatus.Pending]: "bg-amber-500/20 text-amber-300 border border-amber-500/30",
    [PaymentStatus.Processing]: "bg-sky-500/20 text-sky-300 border border-sky-500/30",
    [PaymentStatus.Completed]: "bg-emerald-500/20 text-emerald-300 border border-emerald-500/30",
    [PaymentStatus.Failed]: "bg-rose-500/20 text-rose-300 border border-rose-500/30",
    [PaymentStatus.Cancelled]: "bg-zinc-500/20 text-zinc-300 border border-zinc-500/30",
  };

  return (
    <section className="space-y-6">
      <PageHeader title={t("title")} description={t("subtitle")} />

      <div className="grid gap-4 md:grid-cols-3">
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("totalBalance")}</p>
          <p className="mt-2 mg-heading-lg">
            {summaryQuery.data
              ? new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND", maximumFractionDigits: 0 }).format(
                  summaryQuery.data.totalBalance
                )
              : "--"}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("totalCredited")}</p>
          <p className="mt-2 mg-heading-lg">
            {summaryQuery.data
              ? new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND", maximumFractionDigits: 0 }).format(
                  summaryQuery.data.totalCredited
                )
              : "--"}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("lastCredit")}</p>
          <p className="mt-2 text-sm font-semibold text-[var(--mg-text-primary)]">
            {summaryQuery.data?.lastTransactionAtUtc
              ? new Date(summaryQuery.data.lastTransactionAtUtc).toLocaleString()
              : t("noTransactionsYet")}
          </p>
        </div>
      </div>

      <div className="mg-card">
        <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("certTitle")}</p>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("certSubtitle")}</p>
          </div>
          <div className="flex flex-col gap-2 md:items-end">
            <label className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("fundLabel")}</label>
            <select
              value={certificateFundId}
              onChange={(e) => setCertificateFundId(e.target.value)}
              className="h-10 min-w-[200px] rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            >
              {fundOptions.map((id) => (
                <option key={id} value={id}>
                  {id}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="mt-6 grid gap-4 sm:grid-cols-3">
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("yourUnits")}</p>
            <p className="mt-1 text-xl font-bold text-[var(--mg-text-primary)]">
              {certificatePositionQuery.data ? certificatePositionQuery.data.unitsBalance.toLocaleString("en-US") : "--"}
            </p>
          </div>
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("totalFundUnits")}</p>
            <p className="mt-1 text-xl font-bold text-[var(--mg-text-primary)]">
              {certificatePositionQuery.data
                ? certificatePositionQuery.data.totalFundUnitsOutstanding.toLocaleString("en-US")
                : "--"}
            </p>
          </div>
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("yourOwnership")}</p>
            <p className="mt-1 text-xl font-bold text-[var(--mg-text-primary)]">
              {certificatePositionQuery.data
                ? `${certificatePositionQuery.data.ownershipPercentage.toLocaleString("en-US", { maximumFractionDigits: 4 })}%`
                : "--"}
            </p>
          </div>
        </div>

        <div className="mt-6 border-t border-[var(--mg-border)] pt-6">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("requestSection")}</p>
          <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("requestHelp")}</p>
          <div className="mt-4 grid gap-3 md:grid-cols-2 lg:grid-cols-3">
            <select
              value={requestType}
              onChange={(e) => setRequestType(e.target.value as CertificateMovementType)}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            >
              <option value="Issuance">{t("optIssuance")}</option>
              <option value="Redemption">{t("optRedemption")}</option>
            </select>
            <input
              value={certificateUnits}
              onChange={(e) => setCertificateUnits(e.target.value)}
              type="number"
              min="0"
              step="0.000001"
              placeholder={t("placeholderUnits")}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            />
            <MoneyInput
              value={certificateAmount}
              onChange={setCertificateAmount}
              allowDecimals={false}
              placeholder={t("placeholderAmount")}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
            />
            <input
              value={referenceId}
              onChange={(e) => setReferenceId(e.target.value)}
              placeholder={t("placeholderRef")}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] md:col-span-2"
            />
            <input
              value={requestNote}
              onChange={(e) => setRequestNote(e.target.value)}
              placeholder={t("placeholderNote")}
              className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)] md:col-span-2"
            />
            <button
              type="button"
              className="mg-btn-primary h-10 text-sm"
              disabled={submitRequestMutation.isPending}
              onClick={() =>
                submitRequestMutation.mutate({
                  type: requestType,
                  fundId: certificateFundId,
                  units: Number(certificateUnits),
                  amount: Number(certificateAmount),
                  currency: "VND",
                  referenceId: referenceId.trim() || undefined,
                  note: requestNote.trim() || undefined,
                  idempotencyKey: createIdempotencyKey(),
                })
              }
            >
              {submitRequestMutation.isPending ? t("submitting") : t("submitRequest")}
            </button>
          </div>
          {submitRequestMutation.isSuccess && (
            <p className="mt-3 text-sm text-emerald-400">
              {t("requestRecorded", { status: submitRequestMutation.data.status })}
            </p>
          )}
          {submitRequestMutation.isError && <p className="mt-3 text-sm text-rose-400">{t("submitError")}</p>}
        </div>

        <div className="mt-6 overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                <th className="py-2 pr-4">{t("colType")}</th>
                <th className="py-2 pr-4">{t("colUnits")}</th>
                <th className="py-2 pr-4">{t("colAmount")}</th>
                <th className="py-2 pr-4">{t("colCurrency")}</th>
                <th className="py-2 pr-4">{t("colOccurred")}</th>
              </tr>
            </thead>
            <tbody>
              {certificateMovementsQuery.isLoading && (
                <tr>
                  <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                    {t("loadingMovements")}
                  </td>
                </tr>
              )}
              {certificateMovementsQuery.error && (
                <tr>
                  <td colSpan={5} className="py-6 text-center text-rose-400">
                    {t("failedMovements")}
                  </td>
                </tr>
              )}
              {!certificateMovementsQuery.isLoading &&
                !certificateMovementsQuery.error &&
                (certificateMovementsQuery.data?.length ?? 0) === 0 && (
                  <tr>
                    <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                      {t("noMovements")}
                    </td>
                  </tr>
                )}
              {certificateMovementsQuery.data?.map((item) => (
                <tr key={item.movementId} className="border-b border-[var(--mg-border-ghost)]">
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)]">{item.type}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)]">{item.units.toLocaleString("en-US")}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)]">
                    {new Intl.NumberFormat("vi-VN", { style: "currency", currency: item.currency }).format(item.amount)}
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{item.currency}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(item.occurredAtUtc).toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="mg-card">
        <div className="flex items-center justify-between">
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">{t("recentDeposits")}</p>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("depositsHelp")}</p>
          </div>
        </div>

        <div className="mt-4 overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                <th className="py-2 pr-4">{t("colTransaction")}</th>
                <th className="py-2 pr-4">{t("colAmount")}</th>
                <th className="py-2 pr-4">{t("colProvider")}</th>
                <th className="py-2 pr-4">{t("colStatus")}</th>
                <th className="py-2 pr-4">{t("colInitiated")}</th>
                <th className="py-2 pr-4">{t("colAction")}</th>
              </tr>
            </thead>
            <tbody>
              {depositsQuery.isLoading && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    {t("loadingDeposits")}
                  </td>
                </tr>
              )}
              {depositsQuery.error && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-rose-400">
                    {t("failedDeposits")}
                  </td>
                </tr>
              )}
              {!depositsQuery.isLoading && !depositsQuery.error && (depositsQuery.data?.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    {t("noDeposits")}
                  </td>
                </tr>
              )}
              {depositsQuery.data?.map((item) => (
                <tr key={item.transactionId} className="border-b border-[var(--mg-border-ghost)]">
                  <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{item.transactionId}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)] font-semibold">
                    {new Intl.NumberFormat("vi-VN", { style: "currency", currency: item.currency }).format(item.amount)}
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{item.provider}</td>
                  <td className="py-3 pr-4">
                    <span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-semibold ${statusClasses[item.status]}`}>
                      {item.status}
                    </span>
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(item.initiatedAt).toLocaleString()}</td>
                  <td className="py-3 pr-4">
                    <Link href={`/deposit/${item.transactionId}`} className="text-[var(--mg-accent-start)] hover:underline text-xs font-semibold">
                      {tc("track")}
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="mg-card">
        <div className="grid gap-3 md:grid-cols-4">
          <input
            value={currency}
            onChange={(e) => {
              setCurrency(e.target.value.toUpperCase());
              setPage(1);
            }}
            placeholder={t("placeholderCurrency")}
            className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
          />
          <input
            type="date"
            value={fromDate}
            onChange={(e) => {
              setFromDate(e.target.value);
              setPage(1);
            }}
            className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
          />
          <input
            type="date"
            value={toDate}
            onChange={(e) => {
              setToDate(e.target.value);
              setPage(1);
            }}
            className="h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
          />
          <button
            onClick={() => {
              setCurrency("");
              setFromDate("");
              setToDate("");
              setPage(1);
            }}
            className="mg-btn-secondary py-2 text-sm"
          >
            {tc("resetFilters")}
          </button>
        </div>

        <div className="mt-6 overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-[var(--mg-border)]">
                <th className="py-2 pr-4">{t("colTransaction")}</th>
                <th className="py-2 pr-4">{t("colAmount")}</th>
                <th className="py-2 pr-4">{t("colProvider")}</th>
                <th className="py-2 pr-4">{t("colMethod")}</th>
                <th className="py-2 pr-4">{t("colOccurred")}</th>
                <th className="py-2 pr-4">{t("colCredited")}</th>
              </tr>
            </thead>
            <tbody>
              {transactionsQuery.isLoading && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    {t("loadingTx")}
                  </td>
                </tr>
              )}
              {transactionsQuery.error && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-rose-400">
                    {t("failedTx")}
                  </td>
                </tr>
              )}
              {!transactionsQuery.isLoading && !transactionsQuery.error && (transactionsQuery.data?.items.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    {t("noTx")}
                  </td>
                </tr>
              )}
              {transactionsQuery.data?.items.map((item) => (
                <tr key={item.transactionId} className="border-b border-[var(--mg-border-ghost)]">
                  <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{item.transactionId}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-primary)] font-semibold">
                    {new Intl.NumberFormat("vi-VN", { style: "currency", currency: item.currency }).format(item.amount)}
                  </td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{item.provider}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{item.method}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(item.occurredAtUtc).toLocaleString()}</td>
                  <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(item.creditedAtUtc).toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="mt-4 flex items-center justify-between">
          <p className="text-xs text-[var(--mg-text-muted)]">
            {tc("pageOf", { page, totalPages, count: transactionsQuery.data?.total ?? 0 })}
          </p>
          <div className="flex gap-2">
            <button
              className="mg-btn-secondary py-1 px-3 text-xs"
              onClick={() => setPage((p) => Math.max(1, p - 1))}
              disabled={page <= 1}
            >
              {tc("prev")}
            </button>
            <button
              className="mg-btn-secondary py-1 px-3 text-xs"
              onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
              disabled={page >= totalPages}
            >
              {tc("next")}
            </button>
          </div>
        </div>
      </div>
    </section>
  );
}
