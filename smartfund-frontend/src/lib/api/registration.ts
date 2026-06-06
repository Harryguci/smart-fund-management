import { getClientEnv } from "@/lib/env/client";
import { ApiError } from "@/lib/api/errors";
import { apiRequest } from "@/lib/api/http";

async function parseJsonError(res: Response): Promise<ApiError> {
  let message = `Request failed (${res.status})`;
  let code: string | undefined;
  try {
    const payload = (await res.json()) as {
      error?: string | { message?: string; code?: string };
    };
    if (typeof payload.error === "string") {
      message = payload.error;
    } else if (payload.error && typeof payload.error === "object") {
      if (payload.error.message) message = payload.error.message;
      if (payload.error.code) code = payload.error.code;
    }
  } catch {
    // ignore
  }
  return new ApiError(message, res.status, code);
}

export type PublicRegisterInvestorPayload = {
  ekycSessionId: string;
  ekycCompletionToken: string;
  userName: string;
  emailAddress: string;
  password: string;
  appName: string;
  phone: string;
};

export async function registerInvestorPublic(body: PublicRegisterInvestorPayload): Promise<void> {
  await apiRequest<unknown>("/api/public/registration/investor", {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
    },
    body: JSON.stringify(body),
  });
}

export type PublicRegisterSpecialistPayload = {
  userName: string;
  emailAddress: string;
  password: string;
  appName: string;
  department: string;
  reason: string;
};

export async function registerSpecialistPublic(body: PublicRegisterSpecialistPayload): Promise<void> {
  await apiRequest<unknown>("/api/public/registration/specialist", {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
    },
    body: JSON.stringify(body),
  });
}
