"use client";

import { useTheme } from "./providers";
import { Moon, Sun } from "lucide-react";

export function ThemeToggle() {
  const { themeMode, setThemeMode } = useTheme();

  const toggleTheme = () => {
    const newTheme = themeMode === "dark" ? "light" : "dark";
    setThemeMode(newTheme);
  };

  // Determine which icon to show based on current theme
  // If theme is dark, show sun (to switch to light)
  // If theme is light, show moon (to switch to dark)
  const icon = themeMode === "dark" ? <Sun className="h-5 w-5" /> : <Moon className="h-5 w-5" />;
  const label = `Switch to ${themeMode === "dark" ? "light" : "dark"} theme`;

  return (
    <button
      onClick={toggleTheme}
      className="flex items-center justify-center w-10 h-10 rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
      aria-label={label}
    >
      {icon}
    </button>
  );
}
