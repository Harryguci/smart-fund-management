/** True when pathname is exactly `/admin/investors/{uuid}` (investor detail, not new or nested routes). */
export function isAdminInvestorDetailPath(pathname: string): boolean {
  const normalized = pathname.replace(/\/$/, "") || "/";
  const m = normalized.match(/^\/admin\/investors\/([^/]+)$/);
  if (!m) return false;
  const segment = m[1];
  if (segment === "new") return false;
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(segment);
}
