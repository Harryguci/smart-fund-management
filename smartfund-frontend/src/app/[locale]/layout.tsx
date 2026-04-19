import { NextIntlClientProvider } from 'next-intl';
import { getMessages, getTranslations, setRequestLocale } from 'next-intl/server';
import { notFound } from 'next/navigation';
import { routing, Link } from '../../../i18n/routing';
import LanguageSwitcher from '@/components/LanguageSwitcher';

export default async function LocaleLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ locale: string }>;
}) {
  const { locale } = await params;

  if (!(routing.locales as readonly string[]).includes(locale)) {
    notFound();
  }

  setRequestLocale(locale);
  const messages = await getMessages();
  const t = await getTranslations('Layout');

  return (
    <NextIntlClientProvider locale={locale} messages={messages}>
      <div className="relative min-h-screen">
        <header className="sticky top-0 z-40 border-b border-[var(--mg-border)] bg-[var(--mg-bg-elevated)]/80 backdrop-blur-md">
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
            </div>
            <nav className="flex items-center gap-4">
              <LanguageSwitcher />
            </nav>
          </div>
        </header>
        <nav className="sticky top-16 z-30 border-b border-[var(--mg-border)] bg-[var(--mg-bg-elevated)]/60 backdrop-blur-sm">
          <div className="container mx-auto flex h-12 items-center gap-6 px-4 sm:px-6 lg:px-8">
            <Link href="/admin" className="text-sm font-medium text-[var(--mg-text-primary)] hover:text-[var(--mg-accent-start)]">
              {t('dashboard')}
            </Link>
            <Link href="/admin/accounting" className="text-sm font-medium text-[var(--mg-text-primary)] hover:text-[var(--mg-accent-start)]">
              {t('accounting')}
            </Link>
            <Link href="/admin/accounting/nav" className="text-sm font-medium text-[var(--mg-text-primary)] hover:text-[var(--mg-accent-start)]">
              {t('nav')}
            </Link>
          </div>
        </nav>
        <main className="flex-1">{children}</main>
        <footer className="mt-12 border-t border-[var(--mg-border)] py-6 text-center text-sm text-[var(--mg-text-muted)]">
          <div className="container mx-auto px-4">
            <p>
              &copy; {new Date().getFullYear()} SmartFund — Premium fund management platform.
            </p>
          </div>
        </footer>
      </div>
    </NextIntlClientProvider>
  );
}
