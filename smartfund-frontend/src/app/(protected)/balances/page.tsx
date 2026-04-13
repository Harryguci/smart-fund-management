"use client";

import { useMemo, useState } from "react";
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

const DEFAULT_PAGE_SIZE = 10;

export default function BalancesPage() {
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
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">Wallet Balances</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          View your available balances and deposit transactions.
        </p>
      </div>

      <div className="grid gap-4 md:grid-cols-3">
        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Total balance</p>
          <p className="mt-2 text-2xl font-bold text-white">
            {summaryQuery.data
              ? new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND", maximumFractionDigits: 0 }).format(
                  summaryQuery.data.totalBalance
                )
              : "--"}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Total credited</p>
          <p className="mt-2 text-2xl font-bold text-white">
            {summaryQuery.data
              ? new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND", maximumFractionDigits: 0 }).format(
                  summaryQuery.data.totalCredited
                )
              : "--"}
          </p>
        </div>

        <div className="mg-card">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Last credit</p>
          <p className="mt-2 text-sm font-semibold text-white">
            {summaryQuery.data?.lastTransactionAtUtc
              ? new Date(summaryQuery.data.lastTransactionAtUtc).toLocaleString()
              : "No transactions yet"}
          </p>
        </div>
      </div>

      <div className="mg-card">
        <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Fund certificates</p>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
              Internal registry (not exchange-listed). Your ownership share updates after admin approves a request.
            </p>
          </div>
          <div className="flex flex-col gap-2 md:items-end">
            <label className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Fund</label>
            <select
              value={certificateFundId}
              onChange={(e) => setCertificateFundId(e.target.value)}
              className="h-10 min-w-[200px] rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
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
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Your units</p>
            <p className="mt-1 text-xl font-bold text-white">
              {certificatePositionQuery.data ? certificatePositionQuery.data.unitsBalance.toLocaleString("en-US") : "--"}
            </p>
          </div>
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Total fund units</p>
            <p className="mt-1 text-xl font-bold text-white">
              {certificatePositionQuery.data
                ? certificatePositionQuery.data.totalFundUnitsOutstanding.toLocaleString("en-US")
                : "--"}
            </p>
          </div>
          <div>
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Your ownership</p>
            <p className="mt-1 text-xl font-bold text-white">
              {certificatePositionQuery.data
                ? `${certificatePositionQuery.data.ownershipPercentage.toLocaleString("en-US", { maximumFractionDigits: 4 })}%`
                : "--"}
            </p>
          </div>
        </div>

        <div className="mt-6 border-t border-white/10 pt-6">
          <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Request subscription or redemption</p>
          <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
            Submitted to operations for review. Link a payment reference when subscribing from a completed deposit.
          </p>
          <div className="mt-4 grid gap-3 md:grid-cols-2 lg:grid-cols-3">
            <select
              value={requestType}
              onChange={(e) => setRequestType(e.target.value as CertificateMovementType)}
              className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
            >
              <option value="Issuance">Issuance (subscribe)</option>
              <option value="Redemption">Redemption</option>
            </select>
            <input
              value={certificateUnits}
              onChange={(e) => setCertificateUnits(e.target.value)}
              type="number"
              min="0"
              step="0.000001"
              placeholder="Units"
              className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
            />
            <input
              value={certificateAmount}
              onChange={(e) => setCertificateAmount(e.target.value)}
              type="number"
              min="0"
              step="1"
              placeholder="Amount (VND)"
              className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
            />
            <input
              value={referenceId}
              onChange={(e) => setReferenceId(e.target.value)}
              placeholder="Payment / reference id (optional)"
              className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white md:col-span-2"
            />
            <input
              value={requestNote}
              onChange={(e) => setRequestNote(e.target.value)}
              placeholder="Note to reviewer (optional)"
              className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white md:col-span-2"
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
                  idempotencyKey: crypto.randomUUID(),
                })
              }
            >
              {submitRequestMutation.isPending ? "Submitting..." : "Submit request"}
            </button>
          </div>
          {submitRequestMutation.isSuccess && (
            <p className="mt-3 text-sm text-emerald-400">
              Request recorded (status: {submitRequestMutation.data.status}). An administrator will review it.
            </p>
          )}
          {submitRequestMutation.isError && (
            <p className="mt-3 text-sm text-rose-400">Could not submit request. Check inputs and try again.</p>
          )}
        </div>

        <div className="mt-6 overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                <th className="py-2 pr-4">Type</th>
                <th className="py-2 pr-4">Units</th>
                <th className="py-2 pr-4">Amount</th>
                <th className="py-2 pr-4">Currency</th>
                <th className="py-2 pr-4">Occurred</th>
              </tr>
            </thead>
            <tbody>
              {certificateMovementsQuery.isLoading && (
                <tr>
                  <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                    Loading certificate movements...
                  </td>
                </tr>
              )}
              {certificateMovementsQuery.error && (
                <tr>
                  <td colSpan={5} className="py-6 text-center text-rose-400">
                    Failed to load certificate movements.
                  </td>
                </tr>
              )}
              {!certificateMovementsQuery.isLoading &&
                !certificateMovementsQuery.error &&
                (certificateMovementsQuery.data?.length ?? 0) === 0 && (
                  <tr>
                    <td colSpan={5} className="py-6 text-center text-[var(--mg-text-muted)]">
                      No certificate movements.
                    </td>
                  </tr>
                )}
              {certificateMovementsQuery.data?.map((item) => (
                <tr key={item.movementId} className="border-b border-white/5">
                  <td className="py-3 pr-4 text-white">{item.type}</td>
                  <td className="py-3 pr-4 text-white">{item.units.toLocaleString("en-US")}</td>
                  <td className="py-3 pr-4 text-white">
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
            <p className="text-xs uppercase tracking-wider text-[var(--mg-text-muted)]">Recent deposits</p>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
              Includes pending deposits waiting for specialist confirmation.
            </p>
          </div>
        </div>

        <div className="mt-4 overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                <th className="py-2 pr-4">Transaction</th>
                <th className="py-2 pr-4">Amount</th>
                <th className="py-2 pr-4">Provider</th>
                <th className="py-2 pr-4">Status</th>
                <th className="py-2 pr-4">Initiated</th>
                <th className="py-2 pr-4">Action</th>
              </tr>
            </thead>
            <tbody>
              {depositsQuery.isLoading && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    Loading deposits...
                  </td>
                </tr>
              )}
              {depositsQuery.error && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-rose-400">
                    Failed to load deposits.
                  </td>
                </tr>
              )}
              {!depositsQuery.isLoading && !depositsQuery.error && (depositsQuery.data?.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    No deposits found.
                  </td>
                </tr>
              )}
              {depositsQuery.data?.map((item) => (
                <tr key={item.transactionId} className="border-b border-white/5">
                  <td className="py-3 pr-4 font-mono text-xs text-white">{item.transactionId}</td>
                  <td className="py-3 pr-4 text-white font-semibold">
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
                      Track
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
            placeholder="Currency (e.g. VND)"
            className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
          />
          <input
            type="date"
            value={fromDate}
            onChange={(e) => {
              setFromDate(e.target.value);
              setPage(1);
            }}
            className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
          />
          <input
            type="date"
            value={toDate}
            onChange={(e) => {
              setToDate(e.target.value);
              setPage(1);
            }}
            className="h-10 rounded-lg border border-white/10 bg-black/20 px-3 text-sm text-white"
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
            Reset filters
          </button>
        </div>

        <div className="mt-6 overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="text-left text-[var(--mg-text-muted)] border-b border-white/10">
                <th className="py-2 pr-4">Transaction</th>
                <th className="py-2 pr-4">Amount</th>
                <th className="py-2 pr-4">Provider</th>
                <th className="py-2 pr-4">Method</th>
                <th className="py-2 pr-4">Occurred</th>
                <th className="py-2 pr-4">Credited</th>
              </tr>
            </thead>
            <tbody>
              {transactionsQuery.isLoading && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    Loading transactions...
                  </td>
                </tr>
              )}
              {transactionsQuery.error && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-rose-400">
                    Failed to load transactions.
                  </td>
                </tr>
              )}
              {!transactionsQuery.isLoading && !transactionsQuery.error && (transactionsQuery.data?.items.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={6} className="py-6 text-center text-[var(--mg-text-muted)]">
                    No transactions found.
                  </td>
                </tr>
              )}
              {transactionsQuery.data?.items.map((item) => (
                <tr key={item.transactionId} className="border-b border-white/5">
                  <td className="py-3 pr-4 font-mono text-xs text-white">{item.transactionId}</td>
                  <td className="py-3 pr-4 text-white font-semibold">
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
            Page {page} / {totalPages} ({transactionsQuery.data?.total ?? 0} transactions)
          </p>
          <div className="flex gap-2">
            <button
              className="mg-btn-secondary py-1 px-3 text-xs"
              onClick={() => setPage((p) => Math.max(1, p - 1))}
              disabled={page <= 1}
            >
              Prev
            </button>
            <button
              className="mg-btn-secondary py-1 px-3 text-xs"
              onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
              disabled={page >= totalPages}
            >
              Next
            </button>
          </div>
        </div>
      </div>
    </section>
  );
}
