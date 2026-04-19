import { AdminShell } from "@/components/layout/admin-shell";
import { requireFinanceSession } from "@/lib/auth/session";
import { NextIntlClientProvider } from "next-intl";
import { getLocale, getMessages } from "next-intl/server";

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
        <AdminShell>{children}</AdminShell>
      </div>
    </NextIntlClientProvider>
  );
}

