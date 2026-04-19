/**
 * Maps API investor status (numeric enum, stringified number, enum name, or `INVESTOR.STATUS.N`)
 * to canonical keys used by `Investor.status.*` in messages.
 */
const NUMERIC_TO_KEY: Record<number, string> = {
  0: "Pending",
  1: "Active",
  2: "Suspended",
  3: "Inactive",
  4: "RequiresKyc",
  5: "ComplianceReview",
  6: "Rejected",
};

const NAME_KEYS = new Set([
  "Pending",
  "Active",
  "Suspended",
  "Inactive",
  "RequiresKyc",
  "ComplianceReview",
  "Rejected",
  "Approved",
]);

export function normalizeInvestorStatusKey(status: unknown): string {
  if (status == null) return "Pending";

  if (typeof status === "number" && Number.isFinite(status)) {
    return NUMERIC_TO_KEY[status] ?? "Pending";
  }

  const raw = String(status).trim();
  if (!raw) return "Pending";

  if (NAME_KEYS.has(raw)) return raw;

  if (/^\d+$/.test(raw)) {
    const n = parseInt(raw, 10);
    return NUMERIC_TO_KEY[n] ?? "Pending";
  }

  const suffix = raw.match(/(\d+)\s*$/);
  if (suffix) {
    const n = parseInt(suffix[1], 10);
    if (n in NUMERIC_TO_KEY) return NUMERIC_TO_KEY[n];
  }

  return "Pending";
}

export function investorStatusBadgeClassName(key: string): string {
  if (key === "Active") return "mg-badge-success";
  if (key === "Pending" || key === "RequiresKyc" || key === "ComplianceReview") {
    return "mg-badge-accent opacity-80";
  }
  if (key === "Suspended") {
    return "bg-amber-500/10 text-amber-400 border border-amber-500/30";
  }
  return "bg-white/5 text-[var(--mg-text-muted)] border border-white/10";
}
