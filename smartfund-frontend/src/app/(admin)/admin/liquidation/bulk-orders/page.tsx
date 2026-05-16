"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { useQueryClient } from "@tanstack/react-query";
import {
  Search,
  Filter,
  Package,
  RefreshCw,
  CheckCircle2,
  XCircle,
  AlertCircle,
  Clock,
  ArrowRight,
} from "lucide-react";
import { usePermissions } from "@/lib/auth/permissions";
import { useBulkOrderBatch } from "@/features/trading/queries/use-liquidation";
import type { BulkOrderBatch } from "@/lib/api/admin/types";
import { getBulkOrderBatch } from "@/lib/api/admin/trading";
import Link from "next/link";
import type { Route } from "next";

function formatStatusBadge(status: string) {
  switch (status) {
    case "COMPLETED":
      return "mg-badge-success";
    case "FAILED":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    case "PROCESSING":
      return "bg-sky-500/10 text-sky-400 border border-sky-500/20";
    default:
      return "mg-badge-accent";
  }
}

function formatCurrency(value: number | null | undefined, currency = "USD") {
  if (value == null) return "—";
  return value.toLocaleString(undefined, {
    style: "currency",
    currency,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

export default function AdminBulkOrdersPage() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();
  const { hasPermission } = usePermissions();

  const canView =
    hasPermission("SmartFund.Portfolio.Orders.View") ||
    hasPermission("SmartFund.Portfolio.Orders");

  const [batchId, setBatchId] = React.useState("");
  const [batch, setBatch] = React.useState<BulkOrderBatch | null>(null);
  const [isLoading, setIsLoading] = React.useState(false);
  const [error, setError] = React.useState<string | null>(null);

  const fetchBatch = React.useCallback(async () => {
    if (!accessToken || !batchId.trim()) return;
    setIsLoading(true);
    setError(null);
    try {
      const data = await getBulkOrderBatch(accessToken, batchId.trim());
      setBatch(data);
    } catch {
      setError("Failed to load bulk order batch.");
    } finally {
      setIsLoading(false);
    }
  }, [accessToken, batchId]);

  return (
    <section className="space-y-8">
      {/* Header */}
      <div className="flex flex-col gap-1">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="mg-heading-lg tracking-tight">
              Bulk Order Batches
            </h2>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              View and track bulk order batches generated from liquidation
              plans.
            </p>
          </div>
        </div>
      </div>

      {/* Permission Gate */}
      {!canView && (
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">
            You do not have permission to view bulk order batches.
          </p>
        </div>
      )}

      {/* Search */}
      {canView && (
        <div className="flex flex-wrap items-center gap-4 bg-[var(--mg-bg-subtle)] p-5 rounded-2xl border border-[var(--mg-border-ghost)]">
          <div className="flex items-center gap-2 text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
            <Search className="w-3 h-3" />
            Search
          </div>
          <div className="flex flex-wrap items-center gap-3 flex-1">
            <input
              type="text"
              placeholder="Batch ID"
              className="h-10 w-[360px] bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={batchId}
              onChange={(e) => setBatchId(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === "Enter") fetchBatch();
              }}
            />
            <button
              className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
              onClick={fetchBatch}
              disabled={!batchId.trim() || isLoading}
            >
              {isLoading ? (
                <RefreshCw className="w-3.5 h-3.5 animate-spin mr-1.5" />
              ) : (
                <Search className="w-3.5 h-3.5 mr-1.5" />
              )}
              Look up
            </button>
          </div>
        </div>
      )}

      {/* Batch Detail */}
      {canView && batch && (
        <div className="space-y-6">
          {/* Status Summary */}
          <div className="grid grid-cols-4 gap-4">
            <div className="mg-card">
              <div className="flex items-center gap-2 mb-2">
                <Package className="w-4 h-4 text-[var(--mg-text-muted)]" />
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  Total Orders
                </span>
              </div>
              <p className="mg-heading-lg">
                {batch.totalOrders}
              </p>
            </div>
            <div className="mg-card">
              <div className="flex items-center gap-2 mb-2">
                <CheckCircle2 className="w-4 h-4 text-emerald-400" />
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  Created
                </span>
              </div>
              <p className="text-2xl font-bold text-emerald-400">
                {batch.createdOrders}
              </p>
            </div>
            <div className="mg-card">
              <div className="flex items-center gap-2 mb-2">
                <XCircle className="w-4 h-4 text-rose-400" />
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  Failed
                </span>
              </div>
              <p className="text-2xl font-bold text-rose-400">
                {batch.failedOrders}
              </p>
            </div>
            <div className="mg-card">
              <div className="flex items-center gap-2 mb-2">
                <AlertCircle className="w-4 h-4 text-[var(--mg-text-muted)]" />
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  Status
                </span>
              </div>
              <span
                className={`mg-badge mt-1 ${formatStatusBadge(batch.status)}`}
              >
                {batch.status}
              </span>
            </div>
          </div>

          {/* Batch Details Card */}
          <div className="mg-card">
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center gap-2">
                <Package className="w-4 h-4 text-[var(--mg-text-muted)]" />
                <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                  Batch Details
                </h3>
              </div>
              <span className={`mg-badge ${formatStatusBadge(batch.status)}`}>
                {batch.status}
              </span>
            </div>

            <div className="grid grid-cols-2 gap-6">
              <div className="space-y-3">
                <div>
                  <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    Batch ID
                  </p>
                  <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data break-all">
                    {batch.batchId}
                  </p>
                </div>
                <div>
                  <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    Plan ID
                  </p>
                  <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data break-all">
                    {batch.planId}
                  </p>
                </div>
                <div>
                  <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    Created By
                  </p>
                  <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                    {batch.createdBy}
                  </p>
                </div>
              </div>
              <div className="space-y-3">
                <div>
                  <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    Total Quantity
                  </p>
                  <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                    {batch.totalQuantity.toLocaleString()}
                  </p>
                </div>
                <div>
                  <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    Estimated Proceeds
                  </p>
                  <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                    {formatCurrency(batch.estimatedProceeds)}
                  </p>
                </div>
                <div>
                  <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    Created At
                  </p>
                  <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                    {new Date(batch.createdAt).toLocaleString()}
                  </p>
                </div>
                {batch.completedAt && (
                  <div>
                    <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      Completed At
                    </p>
                    <p className="mt-1 text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                      {new Date(batch.completedAt).toLocaleString()}
                    </p>
                  </div>
                )}
              </div>
            </div>

            {/* Progress Bar */}
            <div className="mt-6 pt-4 border-t border-[var(--mg-border)]">
              <div className="flex items-center justify-between mb-2">
                <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                  Order Creation Progress
                </span>
                <span className="text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                  {batch.createdOrders}/{batch.totalOrders}
                </span>
              </div>
              <div className="w-full h-2 bg-[var(--mg-border)] rounded-full overflow-hidden">
                <div
                  className="h-full bg-gradient-to-r from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] rounded-full transition-all"
                  style={{
                    width: `${
                      batch.totalOrders > 0
                        ? (batch.createdOrders / batch.totalOrders) * 100
                        : 0
                    }%`,
                  }}
                />
              </div>
            </div>

            {/* Navigation */}
            <div className="mt-6 pt-4 border-t border-[var(--mg-border)]">
              <Link
                href={"/admin/liquidation" as Route}
                className="inline-flex items-center gap-1.5 text-xs font-bold text-[var(--mg-accent-start)] hover:text-[var(--mg-accent-end)] transition-colors"
              >
                <ArrowRight className="w-3.5 h-3.5" />
                Back to Liquidation Plans
              </Link>
            </div>
          </div>
        </div>
      )}

      {/* No batch selected */}
      {canView && !batch && !isLoading && !error && (
        <div className="mg-card">
          <div className="flex flex-col items-center justify-center py-16 text-center">
            <Package className="w-12 h-12 text-[var(--mg-text-muted)] mb-4 opacity-30" />
            <p className="text-sm text-[var(--mg-text-muted)] font-medium">
              Enter a batch ID above to view bulk order details.
            </p>
            <p className="text-xs text-[var(--mg-text-muted)] mt-1">
              Batch IDs are generated when creating bulk orders from a
              liquidation plan.
            </p>
          </div>
        </div>
      )}

      {/* Error */}
      {canView && error && (
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">{error}</p>
        </div>
      )}
    </section>
  );
}
