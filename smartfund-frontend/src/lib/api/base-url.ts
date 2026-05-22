import { getClientEnv } from "@/lib/env/client";
import { getServerEnv } from "@/lib/env/server";

/**
 * Resolves the API gateway base URL for server and browser fetch calls.
 *
 * In local development the gateway often listens on HTTP :5000 when the dev HTTPS
 * certificate is missing (see gateway/Program.cs). env.example historically used
 * https://localhost:5000, which causes undici "fetch failed" for every API call.
 */
export function getApiBaseUrl(): string {
  const raw =
    typeof window === "undefined"
      ? (getServerEnv().INTERNAL_API_URL ?? getServerEnv().NEXT_PUBLIC_API_URL)
      : getClientEnv().NEXT_PUBLIC_API_URL;

  return normalizeLocalGatewayUrl(raw.replace(/\/$/, ""));
}

function normalizeLocalGatewayUrl(url: string): string {
  if (process.env.NODE_ENV !== "development" || process.env.FORCE_API_HTTPS === "true") {
    return url;
  }

  let parsed: URL;
  try {
    parsed = new URL(url);
  } catch {
    return url;
  }

  const isLocalGateway =
    (parsed.hostname === "localhost" || parsed.hostname === "127.0.0.1") &&
    (parsed.port === "5000" || (parsed.port === "" && parsed.protocol === "https:"));

  if (isLocalGateway && parsed.protocol === "https:") {
    parsed.protocol = "http:";
    parsed.port = parsed.port || "5000";
    return parsed.origin;
  }

  return url;
}
