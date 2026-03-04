import Link from "next/link";
import type { Route } from "next";

type AppShellProps = {
  children: React.ReactNode;
};

const navItems = [
  { href: "/dashboard", label: "Dashboard" },
  { href: "/profile", label: "Profile" },
  { href: "/ekyc", label: "eKYC" },
  { href: "/balances", label: "Balances" },
] as const satisfies ReadonlyArray<{ href: Route; label: string }>;

export function AppShell({ children }: AppShellProps) {
  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b bg-white">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-6 py-4">
          <h1 className="text-lg font-semibold">SFMS Investor Portal</h1>
          <nav className="flex items-center gap-4 text-sm">
            {navItems.map((item) => (
              <Link key={item.href} href={item.href} className="hover:text-sky-700">
                {item.label}
              </Link>
            ))}
            <Link href="/admin" className="text-xs text-slate-600 hover:text-slate-900">
              Admin console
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
