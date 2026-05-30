import type { AssetClass, TradingOrderStatus } from "@/lib/api/admin/types";

export type WorkflowStep = 1 | 2 | 3 | 4 | 5;

export const STATUS_OPTIONS: TradingOrderStatus[] = [
  "Draft",
  "Submitted",
  "Approved",
  "Rejected",
  "PartiallyExecuted",
  "Completed",
  "Cancelled",
];

export const ASSET_CLASS_OPTIONS: AssetClass[] = [
  "Stock",
  "Bond",
  "Cash",
  "ETF",
  "RealEstate",
  "Other",
];

export const WORKFLOW_STEPS: WorkflowStep[] = [1, 2, 3, 4, 5];

export function getActiveStep(status: TradingOrderStatus): WorkflowStep {
  switch (status) {
    case "Draft":
      return 1;
    case "Submitted":
      return 2;
    case "Approved":
      return 3;
    case "PartiallyExecuted":
      return 4;
    case "Completed":
      return 5;
    case "Rejected":
    case "Cancelled":
      return 2;
    default:
      return 1;
  }
}

export function isTerminalStatus(status: TradingOrderStatus): boolean {
  return status === "Rejected" || status === "Cancelled";
}

export function canAmend(status: TradingOrderStatus): boolean {
  return status === "Draft" || status === "Approved";
}

export function canCancel(status: TradingOrderStatus): boolean {
  return ["Draft", "Submitted", "Approved"].includes(status);
}

export function canRecordExecution(status: TradingOrderStatus): boolean {
  return status === "Approved" || status === "PartiallyExecuted";
}

export function isIlliquid(assetClass: AssetClass | string): boolean {
  const cls = assetClass.toString().toLowerCase();
  return cls === "realestate" || cls === "other";
}

export function isListedAssetClass(assetClass: AssetClass): boolean {
  return assetClass === "Stock" || assetClass === "Bond" || assetClass === "ETF";
}

export function filterSymbolSuggestions(
  symbols: string[],
  input: string,
  limit = 25,
): string[] {
  const needle = input.trim().toUpperCase();
  if (!needle) return symbols.slice(0, limit);
  const startsWith = symbols.filter((s) => s.startsWith(needle));
  const contains = symbols.filter(
    (s) => !s.startsWith(needle) && s.includes(needle),
  );
  return [...startsWith, ...contains].slice(0, limit);
}

export function formatStatusBadge(status: TradingOrderStatus) {
  switch (status) {
    case "Approved":
    case "Completed":
      return "mg-badge-success";
    case "Rejected":
    case "Cancelled":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    case "Submitted":
      return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
    case "PartiallyExecuted":
      return "bg-sky-500/10 text-sky-400 border border-sky-500/20";
    default:
      return "mg-badge-accent";
  }
}

export function formatTifBadge(tif?: string | null) {
  switch (tif) {
    case "Day":
      return "bg-blue-500/10 text-blue-400 border border-blue-500/20";
    case "GTC":
      return "bg-purple-500/10 text-purple-400 border border-purple-500/20";
    case "IOC":
      return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
    case "FOK":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    default:
      return "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]";
  }
}

export function getRemainingQty(order: {
  quantity: number;
  executedQuantity: number;
}): number {
  return Math.max(0, order.quantity - order.executedQuantity);
}
