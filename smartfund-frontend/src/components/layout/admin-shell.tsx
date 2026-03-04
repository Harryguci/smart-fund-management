import Link from "next/link";
import type { Route } from "next";

type AdminShellProps = {
  children: React.ReactNode;
};

const adminNavItems = [
  { href: "/admin", label: "Dashboard" },
  { href: "/admin/funds", label: "Funds" },
  { href: "/admin/flows", label: "Flows" },
  { href: "/admin/risk", label: "Risk" },
  { href: "/admin/audit", label: "Audit" },
] as const satisfies ReadonlyArray<{ href: Route; label: string }>;

export function AdminShell({ children }: AdminShellProps) {
  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b bg-white">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-6 py-4">
          <h1 className="text-lg font-semibold">SFMS Admin Console</h1>
          <nav className="flex items-center gap-4 text-sm">
            {adminNavItems.map((item) => (
              <Link key={item.href} href={item.href} className="hover:text-sky-700">
                {item.label}
              </Link>
            ))}
            <Link href="/dashboard" className="text-xs text-slate-600 hover:text-slate-900">
              Investor portal
            </Link>
            <Link href="/auth/signout" className="rounded bg-slate-900 px-3 py-1 text-white">
              Sign out
            </Link>
          </nav>
        </div>
      </header>
      <main className="mx-auto max-w-6xl px-6 py-8">{children}</main>
    </div>
  );
}

