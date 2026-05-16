"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { useQueryClient } from "@tanstack/react-query";
import {
  Plus,
  Filter,
  Search,
  RefreshCw,
  Layers,
  DollarSign,
  Calendar,
  Clock,
  CheckCircle2,
  XCircle,
  AlertCircle,
  ArrowUpDown,
} from "lucide-react";
import { usePermissions } from "@/lib/auth/permissions";
import {
  useTaxLotStrategies,
  useCreateTaxLotMutation,
  useUpdateTaxLotMutation,
} from "@/features/trading/queries/use-liquidation";
import type { TaxLot, TaxLotSelectionStrategy } from "@/lib/api/admin/types";
import { getLiquidationPlanTaxLots } from "@/lib/api/admin/trading";

function formatStrategy(strategy: TaxLotSelectionStrategy) {
  switch (strategy) {
    case "FIFO":
      return "FIFO";
    case "LIFO":
      return "LIFO";
    case "HighestCost":
      return "Highest Cost";
    case "SpecificIdentification":
      return "Specific ID";
    case "WeightedAverage":
      return "Weighted Avg";
    default:
      return strategy;
  }
}

function formatCurrency(value: number, currency = "USD") {
  return value.toLocaleString(undefined, {
    style: "currency",
    currency,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

export default function AdminTaxLotsPage() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();
  const { hasPermission } = usePermissions();

  const canCreate = hasPermission("SmartFund.Portfolio.Orders.Create");
  const canView =
    hasPermission("SmartFund.Portfolio.Orders.View") ||
    hasPermission("SmartFund.Portfolio.Orders");

  const [portfolioId, setPortfolioId] = React.useState("");
  const [symbolFilter, setSymbolFilter] = React.useState("");
  const [showInactive, setShowInactive] = React.useState(false);
  const [isCreateOpen, setIsCreateOpen] = React.useState(false);
  const [editingLot, setEditingLot] = React.useState<TaxLot | null>(null);

  const strategiesQuery = useTaxLotStrategies();
  const createMutation = useCreateTaxLotMutation();
  const updateMutation = useUpdateTaxLotMutation();

  // Fetch tax lots for the given portfolio
  const [taxLots, setTaxLots] = React.useState<TaxLot[]>([]);
  const [isLoading, setIsLoading] = React.useState(false);
  const [error, setError] = React.useState<string | null>(null);

  const fetchTaxLots = React.useCallback(async () => {
    if (!accessToken || !portfolioId) return;
    setIsLoading(true);
    setError(null);
    try {
      const data = await getLiquidationPlanTaxLots(accessToken, portfolioId);
      setTaxLots(data);
    } catch {
      setError("Failed to load tax lots.");
    } finally {
      setIsLoading(false);
    }
  }, [accessToken, portfolioId]);

  React.useEffect(() => {
    if (portfolioId) {
      fetchTaxLots();
    }
  }, [portfolioId, fetchTaxLots]);

  const filteredLots = React.useMemo(() => {
    let lots = taxLots;
    if (!showInactive) {
      lots = lots.filter((l) => l.isActive);
    }
    if (symbolFilter.trim()) {
      const q = symbolFilter.trim().toUpperCase();
      lots = lots.filter((l) => l.symbol.toUpperCase().includes(q));
    }
    return lots;
  }, [taxLots, showInactive, symbolFilter]);

  const totalAvailableQuantity = React.useMemo(
    () => filteredLots.reduce((sum, l) => sum + l.availableQuantity, 0),
    [filteredLots],
  );

  const totalCostBasis = React.useMemo(
    () => filteredLots.reduce((sum, l) => sum + l.costBasis, 0),
    [filteredLots],
  );

  return (
    <section className="space-y-8">
      {/* Header */}
      <div className="flex flex-col gap-1">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="mg-heading-lg tracking-tight">
              Tax Lots
            </h2>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              Manage individual purchase lots for tax optimization, cost basis
              tracking, and liquidation assignment.
            </p>
          </div>
          {canCreate && (
            <button
              onClick={() => setIsCreateOpen(true)}
              className="mg-button mg-button-primary h-10 px-4 text-sm font-bold inline-flex items-center gap-2"
            >
              <Plus className="w-4 h-4" />
              New tax lot
            </button>
          )}
        </div>
      </div>

      {/* Permission Gate */}
      {!canView && (
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">
            You do not have permission to view tax lots.
          </p>
        </div>
      )}

      {/* Filters */}
      {canView && (
        <div className="flex flex-wrap items-center gap-4 bg-[var(--mg-bg-subtle)] p-5 rounded-2xl border border-[var(--mg-border-ghost)]">
          <div className="flex items-center gap-2 text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
            <Filter className="w-3 h-3" />
            Filters
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <input
              type="text"
              placeholder="Portfolio ID *"
              className="h-10 w-[280px] bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={portfolioId}
              onChange={(e) => setPortfolioId(e.target.value)}
            />
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-[var(--mg-text-muted)]" />
              <input
                type="text"
                placeholder="Symbol filter"
                className="h-10 w-[160px] bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl pl-9 pr-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={symbolFilter}
                onChange={(e) => setSymbolFilter(e.target.value)}
              />
            </div>
            <label className="flex items-center gap-2 cursor-pointer">
              <input
                type="checkbox"
                className="w-4 h-4 rounded border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] accent-[var(--mg-accent-start)]"
                checked={showInactive}
                onChange={(e) => setShowInactive(e.target.checked)}
              />
              <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">
                Show inactive
              </span>
            </label>
            <button
              className="mg-button h-10 px-3 text-[11px] font-bold"
              onClick={fetchTaxLots}
              disabled={!portfolioId || isLoading}
            >
              <RefreshCw
                className={`w-3.5 h-3.5 mr-1.5 ${isLoading ? "animate-spin" : ""}`}
              />
              Refresh
            </button>
          </div>
        </div>
      )}

      {/* Summary Cards */}
      {canView && portfolioId && filteredLots.length > 0 && (
        <div className="grid grid-cols-3 gap-4">
          <div className="mg-card">
            <div className="flex items-center gap-2 mb-2">
              <Layers className="w-4 h-4 text-[var(--mg-text-muted)]" />
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                Total Lots
              </span>
            </div>
            <p className="mg-heading-lg">
              {filteredLots.length}
            </p>
          </div>
          <div className="mg-card">
            <div className="flex items-center gap-2 mb-2">
              <ArrowUpDown className="w-4 h-4 text-[var(--mg-text-muted)]" />
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                Available Qty
              </span>
            </div>
            <p className="mg-heading-lg">
              {totalAvailableQuantity.toLocaleString()}
            </p>
          </div>
          <div className="mg-card">
            <div className="flex items-center gap-2 mb-2">
              <DollarSign className="w-4 h-4 text-[var(--mg-text-muted)]" />
              <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                Total Cost Basis
              </span>
            </div>
            <p className="mg-heading-lg">
              {formatCurrency(totalCostBasis)}
            </p>
          </div>
        </div>
      )}

      {/* Main Content */}
      {canView && (
        <div className="mg-card p-0 overflow-hidden">
          <div className="bg-[var(--mg-bg-subtle)] px-6 py-3 border-b border-[var(--mg-border-ghost)] flex items-center justify-between">
            <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
              Tax Lots
            </span>
            <span className="mg-badge mg-badge-accent font-bold">
              {filteredLots.length} records
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
              <thead className="bg-[var(--mg-bg-subtle)]">
                <tr>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Symbol
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Total Qty
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Available
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Reserved
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Cost/Unit
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Cost Basis
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Holding Days
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Status
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    Actions
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                {isLoading && (
                  <tr>
                    <td colSpan={9} className="px-6 py-20 text-center">
                      <div className="w-8 h-8 mx-auto rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin mb-3" />
                      <span className="text-xs text-[var(--mg-text-muted)] font-bold uppercase tracking-widest">
                        Loading...
                      </span>
                    </td>
                  </tr>
                )}
                {error && (
                  <tr>
                    <td
                      colSpan={9}
                      className="px-6 py-20 text-center text-sm text-rose-400 font-medium"
                    >
                      {error}
                    </td>
                  </tr>
                )}
                {!isLoading && !error && !portfolioId && (
                  <tr>
                    <td
                      colSpan={9}
                      className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium"
                    >
                      Enter a Portfolio ID above to view tax lots.
                    </td>
                  </tr>
                )}
                {!isLoading &&
                  !error &&
                  portfolioId &&
                  filteredLots.length === 0 && (
                    <tr>
                      <td
                        colSpan={9}
                        className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium"
                      >
                        No tax lots found for this portfolio.
                      </td>
                    </tr>
                  )}
                {filteredLots.map((lot) => (
                  <tr
                    key={lot.lotId}
                    className="hover:bg-[var(--mg-surface-hover)] transition-colors group"
                  >
                    <td className="px-6 py-4 align-middle">
                      <div className="flex flex-col">
                        <span className="text-sm font-bold text-[var(--mg-text-primary)]">
                          {lot.symbol}
                        </span>
                        <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                          {lot.lotId.slice(0, 8)}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-4 text-right align-middle text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                      {lot.quantity.toLocaleString()}
                    </td>
                    <td className="px-6 py-4 text-right align-middle text-sm font-bold text-emerald-400 mg-data">
                      {lot.availableQuantity.toLocaleString()}
                    </td>
                    <td className="px-6 py-4 text-right align-middle text-sm font-bold text-amber-400 mg-data">
                      {lot.reservedQuantity > 0
                        ? lot.reservedQuantity.toLocaleString()
                        : "—"}
                    </td>
                    <td className="px-6 py-4 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                      {formatCurrency(lot.costPerUnit)}
                    </td>
                    <td className="px-6 py-4 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                      {formatCurrency(lot.costBasis)}
                    </td>
                    <td className="px-6 py-4 text-right align-middle">
                      <div className="flex items-center justify-end gap-1.5">
                        <Calendar className="w-3 h-3 text-[var(--mg-text-muted)]" />
                        <span className="text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                          {lot.holdingDays}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-4 text-right align-middle">
                      {lot.isActive ? (
                        <span className="mg-badge mg-badge-success text-[10px]">
                          Active
                        </span>
                      ) : (
                        <span className="mg-badge bg-rose-500/10 text-rose-400 border border-rose-500/20 text-[10px]">
                          Inactive
                        </span>
                      )}
                    </td>
                    <td className="px-6 py-4 text-right align-middle">
                      <button
                        className="p-1.5 rounded-lg hover:bg-[var(--mg-surface-hover)] transition-colors opacity-0 group-hover:opacity-100"
                        title="Edit tax lot"
                        onClick={() => setEditingLot(lot)}
                      >
                        <svg
                          className="w-4 h-4 text-[var(--mg-text-muted)]"
                          fill="none"
                          viewBox="0 0 24 24"
                          stroke="currentColor"
                          strokeWidth={2}
                        >
                          <path
                            strokeLinecap="round"
                            strokeLinejoin="round"
                            d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z"
                          />
                        </svg>
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Strategies Info */}
      {strategiesQuery.data && strategiesQuery.data.length > 0 && (
        <div className="mg-card">
          <div className="flex items-center gap-2 mb-3">
            <Layers className="w-4 h-4 text-[var(--mg-text-muted)]" />
            <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
              Tax Lot Strategies
            </h3>
          </div>
          <div className="grid grid-cols-2 gap-3">
            {strategiesQuery.data.map((s) => (
              <div
                key={s.strategy}
                className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
              >
                <div className="flex items-center justify-between">
                  <span className="text-xs font-bold text-[var(--mg-text-primary)]">
                    {s.displayName}
                  </span>
                  <span className="text-[10px] mg-badge mg-badge-accent">
                    {s.strategy}
                  </span>
                </div>
                <p className="text-[10px] text-[var(--mg-text-secondary)] mt-1">
                  {s.description}
                </p>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Create Tax Lot Modal */}
      {isCreateOpen && (
        <CreateTaxLotModal
          isLoading={createMutation.isPending}
          errorMessage={
            createMutation.error ? "Failed to create tax lot." : null
          }
          onClose={() => setIsCreateOpen(false)}
          onSubmit={(payload) =>
            createMutation.mutate(payload, {
              onSuccess: () => {
                setIsCreateOpen(false);
                fetchTaxLots();
              },
            })
          }
        />
      )}

      {/* Edit Tax Lot Modal */}
      {editingLot && (
        <EditTaxLotModal
          lot={editingLot}
          isLoading={updateMutation.isPending}
          errorMessage={
            updateMutation.error ? "Failed to update tax lot." : null
          }
          onClose={() => setEditingLot(null)}
          onSubmit={(payload) =>
            updateMutation.mutate(
              { lotId: editingLot.lotId, ...payload },
              {
                onSuccess: () => {
                  setEditingLot(null);
                  fetchTaxLots();
                },
              },
            )
          }
        />
      )}
    </section>
  );
}

// ──────────────────────────────────────────────
// Create Tax Lot Modal
// ──────────────────────────────────────────────

function CreateTaxLotModal(props: {
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (payload: {
    symbol: string;
    quantity: number;
    costBasis: number;
    costPerUnit: number;
    purchaseDate: string;
    settlementDate?: string | null;
    sourceExecutionId?: string | null;
    notes?: string | null;
  }) => void;
}) {
  const [symbol, setSymbol] = React.useState("");
  const [quantity, setQuantity] = React.useState<number | "">("");
  const [costBasis, setCostBasis] = React.useState<number | "">("");
  const [costPerUnit, setCostPerUnit] = React.useState<number | "">("");
  const [purchaseDate, setPurchaseDate] = React.useState("");
  const [settlementDate, setSettlementDate] = React.useState("");
  const [notes, setNotes] = React.useState("");

  const canSubmit =
    symbol.trim().length > 0 &&
    quantity !== "" &&
    Number(quantity) > 0 &&
    costBasis !== "" &&
    Number(costBasis) > 0 &&
    costPerUnit !== "" &&
    Number(costPerUnit) > 0 &&
    purchaseDate.length > 0;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-lg mg-card border border-[var(--mg-border)] shadow-2xl">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              New tax lot
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              Create a manual tax lot entry for cost basis tracking.
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            Close
          </button>
        </div>

        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Symbol *
              </label>
              <input
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={symbol}
                onChange={(e) => setSymbol(e.target.value.toUpperCase())}
                placeholder="AAPL"
              />
            </div>
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Quantity *
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={quantity === "" ? "" : String(quantity)}
                onChange={(e) =>
                  setQuantity(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
                step={1}
              />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Cost Basis *
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={costBasis === "" ? "" : String(costBasis)}
                onChange={(e) =>
                  setCostBasis(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
                step={0.01}
              />
            </div>
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Cost Per Unit *
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={costPerUnit === "" ? "" : String(costPerUnit)}
                onChange={(e) =>
                  setCostPerUnit(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
                step={0.01}
              />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Purchase Date *
              </label>
              <input
                type="date"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={purchaseDate}
                onChange={(e) => setPurchaseDate(e.target.value)}
              />
            </div>
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Settlement Date
              </label>
              <input
                type="date"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={settlementDate}
                onChange={(e) => setSettlementDate(e.target.value)}
              />
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Notes (optional)
            </label>
            <textarea
              className="min-h-16 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Source execution ID, special notes, etc."
            />
          </div>

          {props.errorMessage && (
            <p className="text-xs text-rose-400 font-medium">
              {props.errorMessage}
            </p>
          )}

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              className="mg-button h-10 px-4 text-sm font-bold"
              onClick={props.onClose}
              disabled={props.isLoading}
            >
              Cancel
            </button>
            <button
              className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
              disabled={!canSubmit || props.isLoading}
              onClick={() =>
                props.onSubmit({
                  symbol,
                  quantity: Number(quantity),
                  costBasis: Number(costBasis),
                  costPerUnit: Number(costPerUnit),
                  purchaseDate,
                  settlementDate: settlementDate || null,
                  sourceExecutionId: null,
                  notes: notes.trim() ? notes : null,
                })
              }
            >
              {props.isLoading ? "Creating..." : "Create tax lot"}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}

// ──────────────────────────────────────────────
// Edit Tax Lot Modal
// ──────────────────────────────────────────────

function EditTaxLotModal(props: {
  lot: TaxLot;
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (payload: {
    quantity?: number | null;
    costBasis?: number | null;
    costPerUnit?: number | null;
    purchaseDate?: string | null;
    settlementDate?: string | null;
    isActive?: boolean | null;
    availableQuantity?: number | null;
    notes?: string | null;
  }) => void;
}) {
  const [quantity, setQuantity] = React.useState<number | "">(
    props.lot.quantity,
  );
  const [availableQuantity, setAvailableQuantity] = React.useState<number | "">(
    props.lot.availableQuantity,
  );
  const [costBasis, setCostBasis] = React.useState<number | "">(
    props.lot.costBasis,
  );
  const [costPerUnit, setCostPerUnit] = React.useState<number | "">(
    props.lot.costPerUnit,
  );
  const [purchaseDate, setPurchaseDate] = React.useState(
    props.lot.purchaseDate.slice(0, 10),
  );
  const [isActive, setIsActive] = React.useState(props.lot.isActive);
  const [notes, setNotes] = React.useState(props.lot.notes ?? "");

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-lg mg-card border border-[var(--mg-border)] shadow-2xl">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              Edit tax lot
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              {props.lot.symbol} &middot; {props.lot.lotId.slice(0, 8)}
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            Close
          </button>
        </div>

        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Quantity
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={quantity === "" ? "" : String(quantity)}
                onChange={(e) =>
                  setQuantity(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
              />
            </div>
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Available Qty
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={
                  availableQuantity === "" ? "" : String(availableQuantity)
                }
                onChange={(e) =>
                  setAvailableQuantity(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
              />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Cost Basis
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={costBasis === "" ? "" : String(costBasis)}
                onChange={(e) =>
                  setCostBasis(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
                step={0.01}
              />
            </div>
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Cost Per Unit
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={costPerUnit === "" ? "" : String(costPerUnit)}
                onChange={(e) =>
                  setCostPerUnit(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
                min={0}
                step={0.01}
              />
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Purchase Date
            </label>
            <input
              type="date"
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={purchaseDate}
              onChange={(e) => setPurchaseDate(e.target.value)}
            />
          </div>

          <div className="flex items-center gap-2">
            <input
              type="checkbox"
              id="editIsActive"
              className="w-4 h-4 rounded border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] accent-[var(--mg-accent-start)]"
              checked={isActive}
              onChange={(e) => setIsActive(e.target.checked)}
            />
            <label
              htmlFor="editIsActive"
              className="text-xs text-[var(--mg-text-secondary)]"
            >
              Active
            </label>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Notes
            </label>
            <textarea
              className="min-h-16 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
            />
          </div>

          {props.errorMessage && (
            <p className="text-xs text-rose-400 font-medium">
              {props.errorMessage}
            </p>
          )}

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              className="mg-button h-10 px-4 text-sm font-bold"
              onClick={props.onClose}
              disabled={props.isLoading}
            >
              Cancel
            </button>
            <button
              className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
              disabled={props.isLoading}
              onClick={() =>
                props.onSubmit({
                  quantity: quantity === "" ? null : Number(quantity),
                  availableQuantity:
                    availableQuantity === "" ? null : Number(availableQuantity),
                  costBasis: costBasis === "" ? null : Number(costBasis),
                  costPerUnit: costPerUnit === "" ? null : Number(costPerUnit),
                  purchaseDate: purchaseDate || null,
                  settlementDate: null,
                  isActive: isActive,
                  notes: notes.trim() ? notes : null,
                })
              }
            >
              {props.isLoading ? "Saving..." : "Save changes"}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
