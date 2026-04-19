'use client';

import { useLocale } from 'next-intl';
import { useRouter } from 'next/navigation';
import { useState, useTransition } from 'react';
import { routing } from '../../i18n/routing';
import { setNextIntlLocaleCookie } from '@/lib/i18n/set-locale-cookie';
import { Globe } from 'lucide-react';

export default function LanguageSwitcher() {
  const router = useRouter();
  const currentLocale = useLocale();
  const [isOpen, setIsOpen] = useState(false);
  const [, startTransition] = useTransition();

  const handleLocaleChange = (newLocale: string) => {
    if (newLocale === currentLocale) {
      setIsOpen(false);
      return;
    }
    setNextIntlLocaleCookie(newLocale);
    startTransition(() => {
      router.refresh();
    });
    setIsOpen(false);
  };

  return (
    <div className="relative inline-block text-left">
      <button
        type="button"
        onClick={() => setIsOpen(!isOpen)}
        className="inline-flex items-center gap-2 rounded-md border border-[var(--mg-accent-start)]/30 bg-[var(--mg-accent-start)]/10 px-3 py-2 text-sm font-medium text-[var(--mg-accent-start)] hover:bg-[var(--mg-accent-start)]/20 focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35"
        aria-expanded={isOpen}
        aria-haspopup="true"
      >
        <Globe className="h-4 w-4 shrink-0" aria-hidden="true" />
        <span className="uppercase">{currentLocale}</span>
        <svg
          className="-mr-1 h-4 w-4 text-[var(--mg-text-muted)]"
          fill="none"
          stroke="currentColor"
          viewBox="0 0 24 24"
          xmlns="http://www.w3.org/2000/svg"
        >
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 9l-7 7-7-7" />
        </svg>
      </button>

      {isOpen && (
        <div className="absolute right-0 mt-2 w-32 origin-top-right rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] shadow-[var(--mg-shadow-float)] ring-1 ring-black/5 focus:outline-none">
          <div className="py-1">
            {routing.locales.map((locale) => (
              <button
                key={locale}
                onClick={() => handleLocaleChange(locale)}
                className={`block w-full px-4 py-2 text-left text-sm uppercase hover:bg-[var(--mg-border-ghost)] ${
                  currentLocale === locale
                    ? 'bg-[var(--mg-border-ghost)] text-[var(--mg-accent-start)]'
                    : 'text-[var(--mg-text-primary)]'
                }`}
              >
                {locale === 'en' ? 'English' : locale === 'vi' ? 'Tiếng Việt' : locale}
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
