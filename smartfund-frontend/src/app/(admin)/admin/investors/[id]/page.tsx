"use client";

import { useEffect, useMemo, useState } from "react";
import { useSession } from "next-auth/react";
import {
  useAdminInvestorDetail,
  useAdminInvestorStatusMutation,
  useAdminInvestorBankAccounts,
} from "@/features/admin/queries/use-admin-investors";
import {
  useAdminInvestorWalletAdjustmentMutation,
  useAdminInvestorWalletSummary,
  useAdminInvestorWalletTransactions,
} from "@/features/admin/queries/use-admin-wallets";
import { PageHeader } from "@/components/layout/page-header";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import {
  ArrowLeft,
  CheckCircle,
  XCircle,
  AlertTriangle,
  User,
  MapPin,
  Landmark,
  Calendar,
  Mail,
  Phone,
  Hash,
  ShieldCheck,
  Clock,
  Pencil,
  Wallet,
} from "lucide-react";
import Link from "next/link";
import type { Route } from "next";
import { BankAccountDto } from "@/lib/api/investor-types";
import { Modal } from "antd";
import { useTranslations } from "next-intl";
import { normalizeInvestorStatusKey } from "@/lib/i18n/investor-status";
import { useOptionalAdminTopBarTitle } from "@/components/layout/admin-top-bar-title-context";
import { exportAdminInvestorWalletTransactions } from "@/lib/api/admin/wallets";
import { downloadBlob } from "@/lib/export-utils";
import { createAdminAuditEntry } from "@/lib/api/admin/audit";

export default function AdminInvestorDetailPage() {
  const params = useParams();
  const id = params.id as string;
  const router = useRouter();
  const searchParams = useSearchParams();
  const { data: session } = useSession();
  const fromNotification = searchParams.get("fromNotification") === "1";
  const actionContext = searchParams.get("actionContext");

  const t = useTranslations("Investor");
  const td = (key: string, values?: Record<string, string | number | Date>) =>
    t(`detail.${key}` as Parameters<typeof t>[0], values);
  const adminTopBar = useOptionalAdminTopBarTitle();
  const { data: investor, isLoading, error } = useAdminInvestorDetail(id);
  const { data: bankAccounts, isLoading: bankLoading } = useAdminInvestorBankAccounts(id);
  const walletPageSize = 10;
  const [walletPage, setWalletPage] = useState(1);
  const [walletCurrency, setWalletCurrency] = useState<string>("");
  const [walletFromDate, setWalletFromDate] = useState<string>("");
  const [walletToDate, setWalletToDate] = useState<string>("");
  const [walletAdjustmentOpen, setWalletAdjustmentOpen] = useState(false);
  const [walletAdjustmentAmount, setWalletAdjustmentAmount] = useState("");
  const [walletAdjustmentCurrency, setWalletAdjustmentCurrency] = useState("VND");
  const [walletAdjustmentDirection, setWalletAdjustmentDirection] = useState<"Credit" | "Debit">("Credit");
  const [walletAdjustmentReason, setWalletAdjustmentReason] = useState("");
  const [walletAdjustmentReferenceId, setWalletAdjustmentReferenceId] = useState("");
  const [walletAdjustmentSubmitting, setWalletAdjustmentSubmitting] = useState(false);
  const walletFilters = useMemo(
    () => ({
      fromDate: walletFromDate || undefined,
      toDate: walletToDate || undefined,
      currency: walletCurrency || undefined,
      page: walletPage,
      pageSize: walletPageSize,
    }),
    [walletCurrency, walletFromDate, walletPage, walletToDate]
  );
  const walletOwnerId = investor?.userId;
  const walletSummaryQuery = useAdminInvestorWalletSummary(walletOwnerId);
  const walletTransactionsQuery = useAdminInvestorWalletTransactions(walletOwnerId, walletFilters);
  const statusMutation = useAdminInvestorStatusMutation();
  const walletAdjustmentMutation = useAdminInvestorWalletAdjustmentMutation(walletOwnerId);
  const [modal, contextHolder] = Modal.useModal();

  useEffect(() => {
    if (!adminTopBar) return;
    if (!investor) {
      adminTopBar.setTitleOverride(null);
      return;
    }
    adminTopBar.setTitleOverride(investor.fullName);
    return () => adminTopBar.setTitleOverride(null);
  }, [investor, adminTopBar]);

  useEffect(() => {
    setWalletPage(1);
  }, [id]);

  useEffect(() => {
    setWalletPage(1);
  }, [walletCurrency, walletFromDate, walletToDate]);

  const handleStatusChange = (status: "activate" | "suspend" | "deactivate") => {
    if (!investor) return;
    const modalKeys = {
      activate: { title: "confirmActivateTitle" as const, body: "confirmActivateBody" as const },
      suspend: { title: "confirmSuspendTitle" as const, body: "confirmSuspendBody" as const },
      deactivate: { title: "confirmDeactivateTitle" as const, body: "confirmDeactivateBody" as const },
    };
    const keys = modalKeys[status];
    const ok =
      status === "activate"
        ? t("detail.activate")
        : status === "suspend"
          ? t("detail.suspend")
          : t("detail.deactivate");

    modal.confirm({
      title: td(keys.title),
      content: td(keys.body),
      centered: true,
      okText: ok,
      okButtonProps: {
        danger: status === "deactivate",
        className: status === "activate" ? "bg-emerald-500" : status === "suspend" ? "bg-amber-500" : "bg-rose-500",
      },
      onOk: () => {
        statusMutation.mutate({ id: investor.id, action: status });
      },
    });
  };

  const handleExportWalletCsv = async () => {
    if (!session?.accessToken || !walletOwnerId) return;
    const blob = await exportAdminInvestorWalletTransactions(session.accessToken, walletOwnerId, {
      fromDate: walletFromDate || undefined,
      toDate: walletToDate || undefined,
      currency: walletCurrency || undefined,
    });
    await downloadBlob(blob, `wallet-history-${investor.id}.csv`);
  };

  const handleWalletAdjustmentSubmit = async () => {
    if (!investor) return;
    const amount = Number(walletAdjustmentAmount);
    if (!Number.isFinite(amount) || amount <= 0) {
      modal.error({ title: "Invalid amount", content: "Enter a positive amount." });
      return;
    }
    if (!walletAdjustmentReason.trim()) {
      modal.error({ title: "Reason required", content: "Enter a reason for the adjustment." });
      return;
    }
    setWalletAdjustmentSubmitting(true);
    try {
      const result = await walletAdjustmentMutation.mutateAsync({
        amount,
        currency: walletAdjustmentCurrency.trim() || "VND",
        direction: walletAdjustmentDirection,
        reason: walletAdjustmentReason.trim(),
        referenceId: walletAdjustmentReferenceId.trim() || undefined,
        idempotencyKey: `${investor.id}:${walletAdjustmentDirection}:${walletAdjustmentCurrency}:${amount}:${walletAdjustmentReferenceId.trim() || "manual"}`,
      });

      if (session?.accessToken) {
        await createAdminAuditEntry(session.accessToken, {
          userId: session.user?.id ?? session.user?.email ?? "unknown",
          userName: session.user?.name ?? session.user?.email ?? undefined,
          action: "WalletAdjustment",
          entityType: "transaction",
          entityId: result.transaction.transactionId,
          entityDisplay: investor.fullName,
          details: JSON.stringify({
            investorId: investor.id,
            direction: walletAdjustmentDirection,
            amount,
            currency: result.transaction.currency,
            reason: walletAdjustmentReason.trim(),
            referenceId: walletAdjustmentReferenceId.trim() || null,
            provider: result.transaction.provider,
            method: result.transaction.method,
          }),
          result: "Success",
        });
      }

      setWalletAdjustmentOpen(false);
      setWalletAdjustmentAmount("");
      setWalletAdjustmentReason("");
      setWalletAdjustmentReferenceId("");
    } catch (error) {
      const message = error instanceof Error ? error.message : "Wallet adjustment failed.";
      modal.error({ title: "Adjustment failed", content: message });
    } finally {
      setWalletAdjustmentSubmitting(false);
    }
  };

  if (isLoading) {
    return (
      <div className="space-y-6">
        <p className="text-sm text-[var(--mg-text-muted)]">{td("loading")}</p>
        <div className="h-6 w-32 bg-[var(--mg-bg-subtle)] rounded-md animate-pulse" />
        <div className="mg-card animate-pulse space-y-4">
          <div className="h-8 w-64 bg-[var(--mg-bg-subtle)] rounded-md" />
          <div className="h-4 w-96 bg-[var(--mg-bg-subtle)] rounded-md" />
        </div>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <div className="mg-card h-64 animate-pulse" />
          <div className="mg-card h-64 animate-pulse" />
        </div>
      </div>
    );
  }

  if (error || !investor) {
    return (
      <div className="p-6">
        <div className="mg-card border-rose-500/30 bg-rose-500/5 text-rose-200">
          <div className="flex items-center gap-3">
            <XCircle className="w-5 h-5" />
            <span>{td("loadError")}</span>
          </div>
        </div>
        <button
          type="button"
          onClick={() => router.back()}
          className="mt-6 inline-flex items-center text-sm font-bold text-[var(--mg-accent-start)] hover:underline"
        >
          <ArrowLeft className="mr-2 h-4 w-4" /> {td("goBack")}
        </button>
      </div>
    );
  }

  const investorStatusKey = normalizeInvestorStatusKey(investor.status);
  const investorStatusLabel = t(`status.${investorStatusKey}` as Parameters<typeof t>[0]);

  return (
    <div className="space-y-6">
      {contextHolder}
      {fromNotification && (
        <div className="mg-card border border-[var(--mg-accent-start)]/30 bg-[var(--mg-accent-start)]/10 text-[var(--mg-text-primary)]">
          {td("notificationBanner", { context: actionContext ?? "pending_review" })}
        </div>
      )}
      <Link href={"/admin/investors" as Route} className="inline-flex items-center text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-widest hover:text-[var(--mg-text-primary)] transition-colors group">
        <ArrowLeft className="mr-2 h-3.5 w-3.5 group-hover:-translate-x-1 transition-transform" />
        {td("backToList")}
      </Link>

      <PageHeader
        title={investor.fullName}
        description={td("investorIdDescription", { id: investor.id })}
        action={
          <div className="flex flex-wrap gap-2">
            <Link
              href={`/admin/investors/${investor.id}/edit` as Route}
              className="mg-btn-secondary py-2.5 px-5 flex items-center gap-2 text-sm"
            >
              <Pencil size={16} /> {td("edit")}
            </Link>
            {investorStatusKey !== "Active" && (
              <button
                type="button"
                onClick={() => handleStatusChange("activate")}
                disabled={statusMutation.isPending}
                className="mg-btn-success py-2.5 px-5 flex items-center gap-2 text-sm shadow-[0_4px_16px_rgba(16,185,129,0.2)]"
              >
                <CheckCircle size={16} /> {td("activate")}
              </button>
            )}
            {investorStatusKey !== "Suspended" && (
              <button
                type="button"
                onClick={() => handleStatusChange("suspend")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-xl bg-amber-500/10 border border-amber-500/30 px-5 py-2.5 text-sm font-bold text-amber-400 hover:bg-amber-500/20 transition-all disabled:opacity-50"
              >
                <AlertTriangle size={16} /> {td("suspend")}
              </button>
            )}
            {investorStatusKey !== "Inactive" && investorStatusKey !== "Pending" && (
              <button
                type="button"
                onClick={() => handleStatusChange("deactivate")}
                disabled={statusMutation.isPending}
                className="inline-flex items-center gap-2 rounded-xl bg-rose-500/10 border border-rose-500/30 px-5 py-2.5 text-sm font-bold text-rose-400 hover:bg-rose-500/20 transition-all disabled:opacity-50"
              >
                <XCircle size={16} /> {td("deactivate")}
              </button>
            )}
          </div>
        }
      />

      <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
        <div className="mg-card lg:col-span-2">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
              <User className="w-5 h-5" />
            </div>
            <h3 className="text-xl font-bold text-[var(--mg-text-primary)] tracking-tight">{td("profileSection")}</h3>
          </div>
          
          <dl className="grid grid-cols-1 sm:grid-cols-2 gap-x-8 gap-y-6">
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <ShieldCheck className="w-3 h-3" /> {td("status")}
              </dt>
              <dd>
                <span className={`mg-badge ${
                  investorStatusKey === "Active" ? "mg-badge-success" :
                  investorStatusKey === "Pending" ? "mg-badge-accent font-bold" :
                  investorStatusKey === "Suspended" ? "bg-amber-500/10 text-amber-400 border border-amber-500/30 font-bold" :
                  "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]"
                }`}>
                  {investorStatusLabel}
                </span>
              </dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Mail className="w-3 h-3" /> {td("email")}
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)] truncate">{investor.email}</dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Phone className="w-3 h-3" /> {td("phone")}
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)]">{investor.phone}</dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Hash className="w-3 h-3" /> {td("identityNumber")}
              </dt>
              <dd className="text-sm font-bold text-[var(--mg-text-primary)] mg-data tracking-wide">{investor.identityNumber}</dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Calendar className="w-3 h-3" /> {td("dateOfBirth")}
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)]">
                {new Date(investor.dateOfBirth).toLocaleDateString()}
              </dd>
            </div>
            
            <div className="space-y-1.5">
              <dt className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5">
                <Clock className="w-3 h-3" /> {td("memberSince")}
              </dt>
              <dd className="text-sm font-medium text-[var(--mg-text-primary)]">
                {new Date(investor.creationTime).toLocaleDateString()}
              </dd>
            </div>
          </dl>
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
              <MapPin className="w-5 h-5" />
            </div>
            <h3 className="text-xl font-bold text-[var(--mg-text-primary)] tracking-tight">{td("addressSection")}</h3>
          </div>
          
          {investor.address ? (
            <address className="not-italic space-y-4">
              <div className="space-y-1">
                <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">{td("street")}</div>
                <div className="text-sm font-medium text-[var(--mg-text-primary)] leading-relaxed">{investor.address.street || td("noStreet")}</div>
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">{td("city")}</div>
                  <div className="text-sm font-medium text-[var(--mg-text-primary)]">{investor.address.city || "—"}</div>
                </div>
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">{td("province")}</div>
                  <div className="text-sm font-medium text-[var(--mg-text-primary)]">{investor.address.province || "—"}</div>
                </div>
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">{td("postalCode")}</div>
                  <div className="text-sm font-bold text-[var(--mg-text-primary)] mg-data">{investor.address.postalCode || "—"}</div>
                </div>
                <div className="space-y-1">
                  <div className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">{td("country")}</div>
                  <div className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">{investor.address.country || "—"}</div>
                </div>
              </div>
            </address>
          ) : (
            <div className="flex flex-col items-center justify-center h-48 border-2 border-dashed border-[var(--mg-border-ghost)] rounded-2xl bg-[var(--mg-bg-subtle)]">
              <MapPin className="w-8 h-8 text-[var(--mg-text-primary)]/10 mb-2" />
              <p className="text-sm text-[var(--mg-text-muted)] font-medium">{td("noAddress")}</p>
            </div>
          )}
        </div>
      </div>

      <div className="mg-card overflow-hidden !p-0 border-[var(--mg-border-ghost)]">
        <div className="flex flex-col gap-4 border-b border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-8 py-6 lg:flex-row lg:items-center lg:justify-between">
          <div className="flex items-center gap-3">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg border border-[var(--mg-accent-start)]/20 bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)]">
              <Wallet className="h-4 w-4" />
            </div>
            <div>
              <h3 className="text-lg font-bold tracking-tight text-[var(--mg-text-primary)]">{td("walletSection")}</h3>
              <p className="mt-1 text-xs text-[var(--mg-text-muted)]">{td("walletTransactions")}</p>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => setWalletAdjustmentOpen(true)}
              className="mg-btn-primary inline-flex items-center gap-2 px-4 py-2 text-sm"
            >
              <Wallet className="h-4 w-4" />
              Adjust wallet
            </button>
            <button
              type="button"
              onClick={() => void handleExportWalletCsv()}
              className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2 text-sm"
            >
              Export CSV
            </button>
          </div>
        </div>

        <div className="grid gap-3 border-b border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-8 py-5 lg:grid-cols-[1fr_auto_auto]">
          <div className="grid gap-3 sm:grid-cols-3">
            <label className="space-y-1">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Currency</span>
              <input
                type="text"
                value={walletCurrency}
                onChange={(e) => setWalletCurrency(e.target.value.toUpperCase())}
                placeholder="VND"
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              />
            </label>
            <label className="space-y-1">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">From date</span>
              <input
                type="date"
                value={walletFromDate}
                onChange={(e) => setWalletFromDate(e.target.value)}
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              />
            </label>
            <label className="space-y-1">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">To date</span>
              <input
                type="date"
                value={walletToDate}
                onChange={(e) => setWalletToDate(e.target.value)}
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              />
            </label>
          </div>
          <div className="rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-4 py-3">
            <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{td("walletTotalBalance")}</p>
            <p className="mt-2 text-xl font-bold text-[var(--mg-text-primary)]">
              {new Intl.NumberFormat("vi-VN", {
                style: "currency",
                currency: walletSummaryQuery.data?.balances[0]?.currency ?? "VND",
                maximumFractionDigits: 0,
              }).format(walletSummaryQuery.data?.totalBalance ?? 0)}
            </p>
          </div>
          <div className="rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-4 py-3">
            <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{td("walletTotalCredited")}</p>
            <p className="mt-2 text-xl font-bold text-[var(--mg-text-primary)]">
              {new Intl.NumberFormat("vi-VN", {
                style: "currency",
                currency: walletSummaryQuery.data?.balances[0]?.currency ?? "VND",
                maximumFractionDigits: 0,
              }).format(walletSummaryQuery.data?.totalCredited ?? 0)}
            </p>
          </div>
        </div>

        {walletSummaryQuery.isLoading || walletTransactionsQuery.isLoading ? (
          <div className="p-10 space-y-6">
            <div className="grid gap-4 md:grid-cols-3">
              <div className="h-24 rounded-2xl bg-[var(--mg-bg-subtle)] animate-pulse" />
              <div className="h-24 rounded-2xl bg-[var(--mg-bg-subtle)] animate-pulse" />
              <div className="h-24 rounded-2xl bg-[var(--mg-bg-subtle)] animate-pulse" />
            </div>
            <div className="h-56 rounded-2xl bg-[var(--mg-bg-subtle)] animate-pulse" />
          </div>
        ) : walletSummaryQuery.error || walletTransactionsQuery.error ? (
          <div className="p-10">
            <div className="rounded-2xl border border-rose-500/20 bg-rose-500/5 p-5 text-rose-200">
              <div className="flex items-center gap-3">
                <XCircle className="h-5 w-5" />
                <span>{td("loadError")}</span>
              </div>
            </div>
          </div>
        ) : (
          <div className="p-8 space-y-8">
            <div className="grid gap-4 xl:grid-cols-[1.1fr_1.4fr]">
              <div className="rounded-2xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-5">
                <div className="flex items-center justify-between gap-3">
                  <div>
                    <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{td("walletBalances")}</p>
                    <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
                      {walletSummaryQuery.data?.balances.length
                        ? `${walletSummaryQuery.data.balances.length} balance rows`
                        : td("walletEmpty")}
                    </p>
                  </div>
                </div>

                <div className="mt-5 space-y-3">
                  {walletSummaryQuery.data?.balances.length ? (
                    walletSummaryQuery.data.balances.map((balance) => (
                      <div
                        key={balance.currency}
                        className="flex items-center justify-between rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-4 py-3"
                      >
                        <div>
                          <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{balance.currency}</p>
                          <p className="text-[11px] text-[var(--mg-text-muted)]">{new Date(balance.updatedAtUtc).toLocaleString()}</p>
                        </div>
                        <p className="text-base font-bold text-[var(--mg-text-primary)]">
                          {new Intl.NumberFormat("vi-VN", {
                            style: "currency",
                            currency: balance.currency,
                            maximumFractionDigits: 0,
                          }).format(balance.balance)}
                        </p>
                      </div>
                    ))
                  ) : (
                    <div className="rounded-xl border border-dashed border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-6 text-center text-sm text-[var(--mg-text-muted)]">
                      {td("walletEmpty")}
                    </div>
                  )}
                </div>
              </div>

              <div className="rounded-2xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] p-5">
                <div className="flex items-center justify-between gap-3">
                  <div>
                    <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">{td("walletTransactions")}</p>
                    <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">
                      {walletTransactionsQuery.data?.total
                        ? `${walletTransactionsQuery.data.total} entries`
                        : td("walletTransactionsEmpty")}
                    </p>
                  </div>
                  {walletTransactionsQuery.data && walletTransactionsQuery.data.total > walletPageSize && (
                    <div className="text-xs text-[var(--mg-text-muted)]">
                      {td("walletTransactionsPage", {
                        page: walletTransactionsQuery.data.page,
                        totalPages: Math.max(1, Math.ceil(walletTransactionsQuery.data.total / walletTransactionsQuery.data.pageSize)),
                      })}
                    </div>
                  )}
                </div>

                <div className="mt-5 overflow-x-auto">
                  <table className="w-full min-w-[900px] text-sm">
                    <thead>
                      <tr className="border-b border-[var(--mg-border)] text-left text-[var(--mg-text-muted)]">
                        <th className="py-2 pr-4">Transaction</th>
                        <th className="py-2 pr-4">{td("walletAmount")}</th>
                        <th className="py-2 pr-4">{td("walletCurrency")}</th>
                        <th className="py-2 pr-4">Source</th>
                        <th className="py-2 pr-4">Note</th>
                        <th className="py-2 pr-4">{td("walletCreditedAt")}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {walletTransactionsQuery.data?.items.length ? (
                        walletTransactionsQuery.data.items.map((item) => (
                          <tr key={item.transactionId} className="border-b border-[var(--mg-border-ghost)]">
                            <td className="py-3 pr-4 font-mono text-xs text-[var(--mg-text-primary)]">{item.transactionId}</td>
                            <td className={`py-3 pr-4 font-semibold ${item.amount < 0 ? "text-rose-300" : "text-emerald-300"}`}>
                              {new Intl.NumberFormat("vi-VN", {
                                style: "currency",
                                currency: item.currency,
                              }).format(item.amount)}
                            </td>
                            <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{item.currency}</td>
                            <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">
                              <div>{item.provider}</div>
                              <div className="text-[11px] text-[var(--mg-text-muted)]">{item.method}</div>
                            </td>
                            <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">
                              {item.note ? <span className="max-w-[260px] truncate">{item.note}</span> : "—"}
                            </td>
                            <td className="py-3 pr-4 text-[var(--mg-text-secondary)]">{new Date(item.creditedAtUtc).toLocaleString()}</td>
                          </tr>
                        ))
                      ) : (
                        <tr>
                          <td colSpan={6} className="py-8 text-center text-[var(--mg-text-muted)]">
                            {td("walletTransactionsEmpty")}
                          </td>
                        </tr>
                      )}
                    </tbody>
                  </table>
                </div>

                {walletTransactionsQuery.data && walletTransactionsQuery.data.total > walletPageSize && (
                  <div className="mt-4 flex items-center justify-between">
                    <p className="text-xs text-[var(--mg-text-muted)]">
                      {td("walletTransactionsPage", {
                        page: walletTransactionsQuery.data.page,
                        totalPages: Math.max(1, Math.ceil(walletTransactionsQuery.data.total / walletTransactionsQuery.data.pageSize)),
                      })}
                    </p>
                    <div className="flex gap-2">
                      <button
                        type="button"
                        className="mg-btn-secondary py-1 px-3 text-xs"
                        onClick={() => setWalletPage((page) => Math.max(1, page - 1))}
                        disabled={walletPage <= 1}
                      >
                        Previous
                      </button>
                      <button
                        type="button"
                        className="mg-btn-secondary py-1 px-3 text-xs"
                        onClick={() =>
                          setWalletPage((page) =>
                            Math.min(
                              Math.max(1, Math.ceil((walletTransactionsQuery.data?.total ?? 0) / walletPageSize)),
                              page + 1,
                            ),
                          )
                        }
                        disabled={walletPage >= Math.max(1, Math.ceil((walletTransactionsQuery.data?.total ?? 0) / walletPageSize))}
                      >
                        Next
                      </button>
                    </div>
                  </div>
                )}
              </div>
            </div>
          </div>
        )}
      </div>

      <Modal
        open={walletAdjustmentOpen}
        onCancel={() => setWalletAdjustmentOpen(false)}
        onOk={() => void handleWalletAdjustmentSubmit()}
        okText="Apply adjustment"
        confirmLoading={walletAdjustmentSubmitting || walletAdjustmentMutation.isPending}
        title="Adjust wallet"
        centered
      >
        <div className="space-y-4 pt-2">
          <label className="space-y-1 block">
            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Direction</span>
            <select
              value={walletAdjustmentDirection}
              onChange={(e) => setWalletAdjustmentDirection(e.target.value as "Credit" | "Debit")}
              className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
            >
              <option value="Credit">Credit</option>
              <option value="Debit">Debit</option>
            </select>
          </label>
          <div className="grid gap-3 sm:grid-cols-2">
            <label className="space-y-1 block">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Amount</span>
              <input
                type="number"
                min="0"
                step="0.01"
                value={walletAdjustmentAmount}
                onChange={(e) => setWalletAdjustmentAmount(e.target.value)}
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              />
            </label>
            <label className="space-y-1 block">
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Currency</span>
              <input
                type="text"
                value={walletAdjustmentCurrency}
                onChange={(e) => setWalletAdjustmentCurrency(e.target.value.toUpperCase())}
                className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              />
            </label>
          </div>
          <label className="space-y-1 block">
            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Reason</span>
            <textarea
              value={walletAdjustmentReason}
              onChange={(e) => setWalletAdjustmentReason(e.target.value)}
              rows={3}
              className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-3 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              placeholder="Describe why the balance is being adjusted"
            />
          </label>
          <label className="space-y-1 block">
            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Reference ID</span>
            <input
              type="text"
              value={walletAdjustmentReferenceId}
              onChange={(e) => setWalletAdjustmentReferenceId(e.target.value)}
              className="h-10 w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none"
              placeholder="Optional reference"
            />
          </label>
        </div>
      </Modal>

      <div className="mg-card overflow-hidden !p-0 border-[var(--mg-border-ghost)]">
        <div className="px-8 py-6 border-b border-[var(--mg-border-ghost)] flex items-center justify-between bg-[var(--mg-bg-subtle)]">
           <div className="flex items-center gap-3">
              <div className="w-8 h-8 rounded-lg bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)]">
                <Landmark className="w-4 h-4" />
              </div>
              <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">{td("bankSection")}</h3>
           </div>
           {bankAccounts && bankAccounts.length > 0 && (
             <span className="mg-badge bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border-[var(--mg-border)]">
               {td("bankTotal", { count: bankAccounts.length })}
             </span>
           )}
        </div>
        
        {bankLoading ? (
           <div className="p-12 text-center space-y-4">
              <div className="inline-block animate-spin rounded-full h-8 w-8 border-2 border-[var(--mg-border)] border-t-[var(--mg-accent-start)]" />
              <p className="text-sm text-[var(--mg-text-muted)] font-medium">{td("bankLoading")}</p>
           </div>
        ) : (!bankAccounts || bankAccounts.length === 0) ? (
           <div className="p-12 text-center flex flex-col items-center">
              <Landmark className="w-12 h-12 text-[var(--mg-text-primary)]/5 mb-4" />
              <p className="text-sm text-[var(--mg-text-muted)] font-medium max-w-xs px-6">
                {td("bankEmpty")}
              </p>
           </div>
        ) : (
          <div className="divide-y divide-white/[0.03]">
             {bankAccounts.map((account: BankAccountDto) => (
                <div key={account.id} className="px-8 py-6 flex items-center justify-between hover:bg-[var(--mg-bg-subtle)] transition-colors">
                   <div className="flex items-center gap-4">
                      <div className="w-12 h-12 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] flex items-center justify-center text-[var(--mg-text-muted)]">
                         <Landmark className="w-6 h-6" />
                      </div>
                      <div>
                         <div className="flex items-center gap-2 font-bold text-[var(--mg-text-primary)] text-base">
                            {account.bankName}
                            {account.isDefault && (
                               <span className="mg-badge-success text-[10px] py-0 px-2 h-5 flex items-center shadow-[0_0_8px_rgba(16,115,129,0.3)]">
                                  {td("primary")}
                               </span>
                            )}
                         </div>
                         <div className="flex items-center gap-3 mt-1 text-xs text-[var(--mg-text-muted)] font-medium uppercase tracking-wider">
                            <span>{td("bankAcct")} <span className="text-[var(--mg-text-primary)] mg-data tracking-widest ml-1">****{account.accountNumber.slice(-4)}</span></span>
                            <span className="w-1 h-1 rounded-full bg-[var(--mg-border-strong)]" />
                            <span>{td("bankHolder")} <span className="text-[var(--mg-text-primary)]/80">{account.accountHolderName}</span></span>
                         </div>
                      </div>
                   </div>
                   <div>
                        <span className={`mg-badge ${
                           account.status === "Active" ? "mg-badge-success" :
                           account.status === "Pending" ? "mg-badge-accent shadow-none opacity-70" :
                           "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border-[var(--mg-border)]"
                       }`}>
                          {account.status}
                       </span>
                   </div>
                </div>
             ))}
          </div>
        )}
      </div>
    </div>
  );
}
