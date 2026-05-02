Integrating `next-intl` into an existing project is a "surgery" that involves restructuring your folder hierarchy to accommodate the `[locale]` path segment.

Follow these steps to migrate your existing Next.js App Router project.

### 1. Install Dependencies
Run the following command in your project root:
```bash
npm install next-intl
```

---

### 2. Restructure Your Application
In the App Router, `next-intl` requires your app content to be wrapped in a `[locale]` folder.

1.  Create a folder named `[locale]` inside `app/` (or `src/app/`).
2.  **Move** your existing pages and layouts (except the root-level layout, if applicable) into this `[locale]` directory.
3.  Your structure should now look like this:
    ```text
    app/
    ├── [locale]/
    │   ├── layout.tsx    # Your main layout, now takes `params`
    │   └── page.tsx      # Your home page
    ├── layout.tsx        # The "root" layout (for redirects)
    └── page.tsx          # (Optional: redirect to default locale)
    ```

---

### 3. Create the Configuration Files
Create an `i18n/` folder in your project root to centralize configuration.

**`i18n/routing.ts`** (Define your supported languages):
```typescript
import {defineRouting} from 'next-intl/routing';
import {createNavigation} from 'next-intl/navigation';

export const routing = defineRouting({
  locales: ['en', 'vi'], // Add your supported locales here
  defaultLocale: 'en'
});

export const {Link, redirect, usePathname, useRouter} = createNavigation(routing);
```

**`i18n/request.ts`** (How to load messages):
```typescript
import {getRequestConfig} from 'next-intl/server';
import {routing} from './routing';

export default getRequestConfig(async ({requestLocale}) => {
  let locale = await requestLocale;
  if (!locale || !routing.locales.includes(locale as any)) {
    locale = routing.defaultLocale;
  }
  return {
    locale,
    messages: (await import(`../messages/${locale}.json`)).default
  };
});
```

---

### 4. Setup Middleware
Create (or update) `middleware.ts` in your root directory to intercept requests and detect the locale.

```typescript
import createMiddleware from 'next-intl/middleware';
import {routing} from './i18n/routing';

export default createMiddleware(routing);

export const config = {
  // Matcher ignores internal Next.js files and static assets
  matcher: ['/', '/(en|vi)/:path*', '/((?!_next|_vercel|.*\\..*).*)']
};
```

---

### 5. Update Your Layouts
Your root `app/[locale]/layout.tsx` needs to set up the `NextIntlClientProvider`.

```tsx
import {NextIntlClientProvider} from 'next-intl';
import {getMessages} from 'next-intl/server';
import {notFound} from 'next/navigation';
import {routing} from '@/i18n/routing';

export default async function LocaleLayout({
  children,
  params
}: {
  children: React.ReactNode;
  params: {locale: string};
}) {
  const {locale} = await params;

  if (!routing.locales.includes(locale as any)) {
    notFound();
  }

  const messages = await getMessages();

  return (
    <html lang={locale}>
      <body>
        <NextIntlClientProvider messages={messages}>
          {children}
        </NextIntlClientProvider>
      </body>
    </html>
  );
}
```

---

### 6. The "Link" Migration
This is the most critical step. Your app links (e.g., `<Link href="/about">`) will break because they don't include the locale prefix.

**Do not** use the standard `next/link`. Instead, import `Link` from your config file:

```tsx
// Instead of import Link from 'next/link';
import {Link} from '@/i18n/routing';

export default function Nav() {
  return <Link href="/about">About</Link>; // Automatically becomes /en/about
}
```

### 7. Create Translation Files
Create a `messages/` folder in your root and add your JSON files:
* `messages/en.json`: `{"Index": {"title": "Hello World"}}`
* `messages/vi.json`: `{"Index": {"title": "Xin chào"}}`

---

### Important Migration Tip
Since you are modifying existing routes, your old URLs (e.g., `/about`) will return a 404 until the middleware is active. Make sure to test your navigation thoroughly, as the `[locale]` prefix is now required for all internal site navigation.

Do you have a large number of existing static routes that will need to be updated with the new `Link` component, or is the project small enough for a quick find-and-replace?