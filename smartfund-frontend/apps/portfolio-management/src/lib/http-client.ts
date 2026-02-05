import { createHttpClient, setDefaultHttpClient } from "@sfms/api-client";

const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL || "https://localhost:44366";

export function initializeHttpClient(
  getAccessToken: () => Promise<string | null>,
) {
  const client = createHttpClient({
    baseURL: API_BASE_URL,
    getAccessToken,
    onUnauthorized: () => {
      if (typeof window !== "undefined") {
        window.location.href = "/api/auth/signin";
      }
    },
  });

  setDefaultHttpClient(client);
  return client;
}
