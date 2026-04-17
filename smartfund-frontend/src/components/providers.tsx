"use client";

import { useEffect, useMemo, useState, createContext, useContext, useCallback } from "react";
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
  const [themeMode, setThemeModeState] = useState<ThemeMode>("dark");

  // Initialize theme on mount
  useEffect(() => {
    const html = document.documentElement;
    
    // First, check localStorage for saved theme
    const saved = localStorage.getItem("sf-theme") as ThemeMode | null;
    if (saved === "dark" || saved === "light") {
      html.dataset.theme = saved;
      html.classList.remove("light", "dark");
      html.classList.add(saved);
      setThemeModeState(saved);
      return;
    }
    
    // Then check data-theme attribute (might be set by server-side rendering)
    const dataTheme = html.dataset.theme;
    if (dataTheme === "light" || dataTheme === "dark") {
      html.classList.remove("light", "dark");
      html.classList.add(dataTheme);
      setThemeModeState(dataTheme);
      return;
    }
    
    // Finally, check system preference
    const prefersDark = window.matchMedia?.("(prefers-color-scheme: dark)").matches;
    const initialTheme = prefersDark ? "dark" : "light";
    html.dataset.theme = initialTheme;
    html.classList.remove("light", "dark");
    html.classList.add(initialTheme);
    setThemeModeState(initialTheme);
  }, []);

  // Function to update theme and persist to localStorage
  const setThemeMode = useCallback((mode: ThemeMode) => {
    localStorage.setItem("sf-theme", mode);
    const html = document.documentElement;
    html.dataset.theme = mode;
    // Also set a class for compatibility
    html.classList.remove("light", "dark");
    html.classList.add(mode);
    setThemeModeState(mode);
  }, []);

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
