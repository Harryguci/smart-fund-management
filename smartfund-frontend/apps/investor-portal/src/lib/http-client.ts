import { createHttpClient, setDefaultHttpClient } from "@sfms/api-client";

const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL || "https://localhost:5000";

// Flag to prevent multiple redirects
let isRedirecting = false;

/**
 * Initialize the HTTP client for the investor portal
 */
export function initializeHttpClient(
  getAccessToken: () => Promise<string | null>,
) {
  const client = createHttpClient({
    baseURL: API_BASE_URL,
    getAccessToken,
    onUnauthorized: () => {
      // Prevent redirect loops - only redirect if not already on auth pages
      if (typeof window !== "undefined" && !isRedirecting) {
        const currentPath = window.location.pathname;

        // Don't redirect if already on auth pages or if we're in the middle of auth flow
        if (
          currentPath.startsWith("/auth/") ||
          currentPath.startsWith("/api/auth/")
        ) {
          return;
        }

        isRedirecting = true;

        // For 401s, force a clean logout so NextAuth session is cleared.
        // This avoids the "authenticated session + 401 API" redirect loop.
        const callbackUrl = encodeURIComponent(currentPath || "/dashboard");
        window.location.href = `/auth/signout?callbackUrl=${callbackUrl}`;

        // Reset flag after a delay to allow for navigation
        setTimeout(() => {
          isRedirecting = false;
        }, 1000);
      }
    },
  });

  setDefaultHttpClient(client);
  return client;
}
