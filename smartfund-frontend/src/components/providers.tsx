"use client";

import { useEffect, useMemo, useState } from "react";
import { QueryClientProvider } from "@tanstack/react-query";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";
import { SessionProvider } from "next-auth/react";
import { createQueryClient } from "@/lib/query/query-client";
import { ConfigProvider, theme } from "antd";

type ProvidersProps = {
  children: React.ReactNode;
};

type ThemeMode = "dark" | "light";

export function Providers({ children }: ProvidersProps) {
  const [queryClient] = useState(() => createQueryClient());
  const [themeMode, setThemeMode] = useState<ThemeMode>(() => {
    if (typeof document === "undefined") return "dark";
    return document.documentElement.dataset.theme === "light" ? "light" : "dark";
  });

  useEffect(() => {
    const readTheme = (): ThemeMode => {
      const t = document.documentElement.dataset.theme;
      return t === "light" ? "light" : "dark";
    };

    const media = window.matchMedia?.("(prefers-color-scheme: dark)");
    const onMediaChange = () => {
      // Only follow system if user hasn't explicitly picked.
      const stored = localStorage.getItem("sf-theme");
      if (stored === "dark" || stored === "light") return;
      document.documentElement.dataset.theme = media?.matches ? "dark" : "light";
      setThemeMode(readTheme());
    };

    media?.addEventListener?.("change", onMediaChange);
    const onStorage = () => setThemeMode(readTheme());
    window.addEventListener("storage", onStorage);
    const obs = new MutationObserver(() => setThemeMode(readTheme()));
    obs.observe(document.documentElement, { attributes: true, attributeFilter: ["data-theme"] });

    return () => {
      media?.removeEventListener?.("change", onMediaChange);
      window.removeEventListener("storage", onStorage);
      obs.disconnect();
    };
  }, []);

  const antdTheme = useMemo(
    () => ({
      algorithm: themeMode === "dark" ? theme.darkAlgorithm : theme.defaultAlgorithm,
    }),
    [themeMode],
  );

  return (
    <ConfigProvider theme={antdTheme}>
      <SessionProvider
        basePath="/api/auth"
        refetchInterval={5 * 60}
        refetchOnWindowFocus={false}
      >
        <QueryClientProvider client={queryClient}>
          {children}
          <ReactQueryDevtools initialIsOpen={false} />
        </QueryClientProvider>
      </SessionProvider>
    </ConfigProvider>
  );
}
