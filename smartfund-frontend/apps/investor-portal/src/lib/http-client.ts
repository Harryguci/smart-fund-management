import { createHttpClient, setDefaultHttpClient } from "@sfms/api-client";

const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL || "https://localhost:44366";

/**
 * Initialize the HTTP client for the investor portal
 */
export function initializeHttpClient(getAccessToken: () => Promise<string | null>) {
  const client = createHttpClient({
    baseURL: API_BASE_URL,
    getAccessToken,
    onUnauthorized: () => {
      // Redirect to sign in on 401
      if (typeof window !== "undefined") {
        window.location.href = "/api/auth/signin";
      }
    },
  });

  setDefaultHttpClient(client);
  return client;
}
