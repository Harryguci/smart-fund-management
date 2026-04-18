/** Roles that may open the admin console from the investor portal (matches Identity seed / requireFinanceSession). */
const ADMIN_CONSOLE_EXACT_ROLES = new Set(["FinanceSpecialist", "Backoffice", "Account", "Admin"]);

export function canAccessAdminConsole(roles: string[] | undefined): boolean {
  if (!Array.isArray(roles)) return false;
  return roles.some((r) => {
    const role = String(r);
    if (ADMIN_CONSOLE_EXACT_ROLES.has(role)) return true;
    return role.toLowerCase() === "admin";
  });
}
