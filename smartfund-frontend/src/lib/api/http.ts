import { getClientEnv } from "@/lib/env/client";
import { ApiError } from "@/lib/api/errors";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";

type RequestOptions = {
  accessToken?: string;
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: string;
};

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const env = getClientEnv();
  const correlationId = globalThis.crypto?.randomUUID?.() ?? `cid-${Date.now()}`;
  const requestUrl = `${env.NEXT_PUBLIC_API_URL}${path}`;

  if (process.env.NODE_ENV !== "production") {
    console.info(`[api] ${options.method ?? "GET"} ${requestUrl} (${correlationId})`);
  }

  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
    method: options.method ?? "GET",
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL, {
      "X-Correlation-Id": correlationId,
      ...(options.accessToken ? { Authorization: `Bearer ${options.accessToken}` } : {}),
    }),
    body: options.body,
    cache: "no-store",
  });

  if (!response.ok) {
    let apiCode: string | undefined;
    let apiMessage: string | undefined;

    try {
      const errorPayload = (await response.json()) as {
        error?: string | { code?: string; message?: string };
      };
      if (typeof errorPayload.error === "string") {
        apiMessage = errorPayload.error;
      } else if (errorPayload.error && typeof errorPayload.error === "object") {
        apiCode = errorPayload.error.code;
        apiMessage = errorPayload.error.message;
      }
    } catch {
      // Ignore response parsing errors and keep default message.
    }

    throw new ApiError(
      apiMessage ?? `API request failed (${correlationId})`,
      response.status,
      apiCode,
    );
  }

  if (process.env.NODE_ENV !== "production") {
    console.info(`[api] completed ${response.status} (${correlationId})`);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const raw = await response.text();
  if (!raw) {
    return undefined as T;
  }

  return JSON.parse(raw) as T;
}
