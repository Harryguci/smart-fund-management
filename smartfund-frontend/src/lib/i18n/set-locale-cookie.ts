/** Cookie name used by next-intl middleware / request config for locale preference. */
export const NEXT_INTL_LOCALE_COOKIE = 'NEXT_LOCALE';

export function setNextIntlLocaleCookie(locale: string): void {
  if (typeof document === 'undefined') return;
  document.cookie = `${NEXT_INTL_LOCALE_COOKIE}=${locale};path=/;max-age=${60 * 60 * 24 * 365};SameSite=Lax`;
}
