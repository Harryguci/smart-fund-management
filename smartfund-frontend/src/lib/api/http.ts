import { Agent as HttpsAgent } from "https";
import { getApiBaseUrl } from "@/lib/api/base-url";
import { ApiError } from "@/lib/api/errors";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import { getServerEnv } from "@/lib/env/server";

const DEFAULT_REQUEST_TIMEOUT_MS = 20_000;

type RequestOptions = {
  accessToken?: string;
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: BodyInit | null;
  headers?: Record<string, string>;
  /** Override fetch abort timeout (default 20s). Use {@link RAG_QUERY_TIMEOUT_MS} for RAG queries. */
  timeoutMs?: number;
};

type NodeFetchInit = RequestInit & {
  agent?: HttpsAgent;
};

function buildServerFetchInit(baseUrl: string, init: RequestInit): NodeFetchInit {
  if (typeof window !== "undefined") {
    return init;
  }

  try {
    const serverEnv = getServerEnv();
    const allowSelfSigned = serverEnv.AUTH_ACCEPT_SELF_SIGNED_CERTS === "true";
    const parsed = new URL(baseUrl);

    if (allowSelfSigned && parsed.protocol === "https:") {
      return {
        ...init,
        agent: new HttpsAgent({ rejectUnauthorized: false }),
      };
    }
  } catch {
    // Fall back to default fetch options when server env is unavailable.
  }

  return init;
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const baseUrl = getApiBaseUrl();
  const correlationId = globalThis.crypto?.randomUUID?.() ?? `cid-${Date.now()}`;
  const requestUrl = `${baseUrl}${path}`;

  if (process.env.NODE_ENV !== "production") {
    console.info(`[api] ${options.method ?? "GET"} ${requestUrl} (${correlationId})`);
  }

  const fetchInit = buildServerFetchInit(baseUrl, {
    method: options.method ?? "GET",
    headers: buildApiFetchHeaders(baseUrl, {
      "X-Correlation-Id": correlationId,
      ...(options.accessToken ? { Authorization: `Bearer ${options.accessToken}` } : {}),
      ...(options.headers ?? {}),
    }),
    body: options.body,
    cache: "no-store",
    signal: AbortSignal.timeout(options.timeoutMs ?? DEFAULT_REQUEST_TIMEOUT_MS),
  });

  const response = await fetch(requestUrl, fetchInit);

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
