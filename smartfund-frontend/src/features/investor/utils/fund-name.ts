/** Format fund id for display when no catalog name is available. */
export function resolveFundName(fundId: string): string {
  const trimmed = fundId.trim();
  if (!trimmed) return fundId;
  return trimmed
    .replace(/^fund[-_]?/i, "")
    .replace(/[-_]+/g, " ")
    .replace(/\b\w/g, (c) => c.toUpperCase());
}

export function resolveFundCode(fundId: string): string {
  const trimmed = fundId.trim();
  const parts = trimmed.split(/[-_]/).filter(Boolean);
  if (parts.length >= 2) {
    return parts
      .slice(-2)
      .map((p) => p.slice(0, 3).toUpperCase())
      .join("");
  }
  return trimmed.slice(0, 6).toUpperCase();
}
