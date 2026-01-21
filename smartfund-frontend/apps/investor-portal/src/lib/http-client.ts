import { createHttpClient, setDefaultHttpClient } from "@sfms/api-client";

const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL || "https://localhost:5000";

// Flag to prevent multiple redirects
let isRedirecting = false;

/**
 * Initialize the HTTP client for the investor portal
 */
export function initializeHttpClient(getAccessToken: () => Promise<string | null>) {
  const client = createHttpClient({
    baseURL: API_BASE_URL,
    getAccessToken,
    onUnauthorized: () => {
      debugger;
      // Prevent redirect loops - only redirect if not already on auth pages
      if (typeof window !== "undefined" && !isRedirecting) {
        const currentPath = window.location.pathname;
        
        // Don't redirect if already on auth pages or if we're in the middle of auth flow
        if (
          currentPath.startsWith("/auth/") ||
          currentPath.startsWith("/api/auth/") ||
          currentPath === "/"
        ) {
          return;
        }

        isRedirecting = true;
        
        // Use Next.js router for better navigation (if available)
        // Otherwise fall back to window.location
        const callbackUrl = encodeURIComponent(currentPath);
        window.location.href = `/auth/signin?callbackUrl=${callbackUrl}`;
        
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
