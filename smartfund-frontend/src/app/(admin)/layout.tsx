import { AdminShell } from "@/components/layout/admin-shell";
import { requireFinanceSession } from "@/lib/auth/session";
import { NextIntlClientProvider } from "next-intl";
import { getLocale, getMessages } from "next-intl/server";
import LanguageSwitcher from "@/components/LanguageSwitcher";

type AdminLayoutProps = {
  children: React.ReactNode;
};

export const dynamic = "force-dynamic";

export default async function AdminLayout({ children }: AdminLayoutProps) {
  await requireFinanceSession();
  const locale = await getLocale();
  const messages = await getMessages();

  return (
    <NextIntlClientProvider locale={locale} messages={messages}>
      <div className="min-h-screen bg-[var(--mg-bg)]">
        <header className="sticky top-0 z-50 border-b border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] shadow-md backdrop-blur-md">
          <div className="container mx-auto flex h-16 items-center justify-between px-4 sm:px-6 lg:px-8">
            <div className="flex items-center gap-3">
              <svg
                className="h-8 w-8 text-[var(--mg-accent-start)]"
                fill="none"
                stroke="currentColor"
                viewBox="0 0 24 24"
                xmlns="http://www.w3.org/2000/svg"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={2}
                  d="M13 10V3L4 14h7v7l9-11h-7z"
                />
              </svg>
              <span className="text-xl font-bold tracking-tight text-[var(--mg-text-primary)]">
                SmartFund
              </span>
              <span className="ml-4 text-sm text-[var(--mg-text-muted)]">Admin</span>
            </div>
            <nav className="flex items-center gap-4">
              <LanguageSwitcher />
            </nav>
          </div>
        </header>
        <AdminShell>{children}</AdminShell>
      </div>
    </NextIntlClientProvider>
  );
}

