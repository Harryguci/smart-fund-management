"use client";

import { useTheme } from "./providers";
import { Moon, Sun } from "lucide-react";

export function ThemeToggle() {
  const { themeMode, setThemeMode } = useTheme();

  const toggleTheme = () => {
    const newTheme = themeMode === "dark" ? "light" : "dark";
    setThemeMode(newTheme);
  };

  return (
    <button
      onClick={toggleTheme}
      className="flex items-center justify-center w-10 h-10 rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
      aria-label={`Switch to ${themeMode === "dark" ? "light" : "dark"} theme`}
    >
      {themeMode === "dark" ? (
        <Sun className="h-5 w-5" />
      ) : (
        <Moon className="h-5 w-5" />
      )}
    </button>
  );
}
