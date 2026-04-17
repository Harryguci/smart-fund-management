"use client";

import { useEffect, useMemo, useState, createContext, useContext } from "react";
import { QueryClientProvider } from "@tanstack/react-query";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";
import { SessionProvider } from "next-auth/react";
import { createQueryClient } from "@/lib/query/query-client";
import { ConfigProvider, theme } from "antd";

type ProvidersProps = {
  children: React.ReactNode;
};

type ThemeMode = "dark" | "light";

interface ThemeContextType {
  themeMode: ThemeMode;
  setThemeMode: (mode: ThemeMode) => void;
}

const ThemeContext = createContext<ThemeContextType | undefined>(undefined);

export function useTheme() {
  const context = useContext(ThemeContext);
  if (!context) {
    throw new Error("useTheme must be used within a Providers");
  }
  return context;
}

export function Providers({ children }: ProvidersProps) {
  const [queryClient] = useState(() => createQueryClient());
  const [themeMode, setThemeModeState] = useState<ThemeMode>(() => {
    if (typeof document === "undefined") return "dark";
    
    // First, check localStorage for saved theme
    const saved = localStorage.getItem("sf-theme") as ThemeMode | null;
    if (saved === "dark" || saved === "light") {
      document.documentElement.dataset.theme = saved;
      return saved;
    }
    
    // Then check data-theme attribute
    const dataTheme = document.documentElement.dataset.theme;
    if (dataTheme === "light" || dataTheme === "dark") {
      return dataTheme;
    }
    
    // Finally, check system preference
    const prefersDark = window.matchMedia?.("(prefers-color-scheme: dark)").matches;
    return prefersDark ? "dark" : "light";
  });

  // Function to update theme and persist to localStorage
  const setThemeMode = (mode: ThemeMode) => {
    localStorage.setItem("sf-theme", mode);
    document.documentElement.dataset.theme = mode;
    setThemeModeState(mode);
  };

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
      const newTheme = media?.matches ? "dark" : "light";
      document.documentElement.dataset.theme = newTheme;
      setThemeModeState(newTheme);
    };

    media?.addEventListener?.("change", onMediaChange);
    
    // Listen for storage events (e.g., from other tabs)
    const onStorage = (e: StorageEvent) => {
      if (e.key === "sf-theme") {
        const newTheme = e.newValue as ThemeMode;
        if (newTheme === "dark" || newTheme === "light") {
          document.documentElement.dataset.theme = newTheme;
          setThemeModeState(newTheme);
        }
      }
    };
    
    window.addEventListener("storage", onStorage);
    
    // Observe changes to data-theme attribute (for external changes)
    const obs = new MutationObserver(() => {
      const newTheme = readTheme();
      if (newTheme !== themeMode) {
        setThemeModeState(newTheme);
      }
    });
    
    obs.observe(document.documentElement, { 
      attributes: true, 
      attributeFilter: ["data-theme"] 
    });

    return () => {
      media?.removeEventListener?.("change", onMediaChange);
      window.removeEventListener("storage", onStorage);
      obs.disconnect();
    };
  }, [themeMode]);

  const antdTheme = useMemo(
    () => ({
      algorithm: themeMode === "dark" ? theme.darkAlgorithm : theme.defaultAlgorithm,
    }),
    [themeMode],
  );

  return (
    <ThemeContext.Provider value={{ themeMode, setThemeMode }}>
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
    </ThemeContext.Provider>
  );
}
