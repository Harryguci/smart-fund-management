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

/** Metadata JSON for `POST /api/public/registration/investor` (multipart field `metadata`). */
export type PublicRegisterInvestorMetadata = {
  userName: string;
  emailAddress: string;
  password: string;
  appName: string;
  fullName: string;
  /** ISO-8601 date/time (e.g. `2000-05-15T12:00:00.000Z`). */
  dateOfBirth: string;
  identityNumber: string;
  phone: string;
  street?: string;
  city?: string;
  province?: string;
  postalCode?: string;
  country?: string;
};

export async function registerInvestorPublic(
  metadata: PublicRegisterInvestorMetadata,
  document: File,
): Promise<void> {
  const env = getClientEnv();
  const fd = new FormData();
  fd.append("metadata", JSON.stringify(metadata));
  fd.append("document", document);
  const correlationId = globalThis.crypto?.randomUUID?.() ?? `cid-${Date.now()}`;
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/public/registration/investor`, {
    method: "POST",
    body: fd,
    headers: { "X-Correlation-Id": correlationId },
    cache: "no-store",
  });
  if (!res.ok) {
    throw await parseJsonError(res);
  }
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
    body: JSON.stringify(body),
  });
}

export type OcrIdentityResult = {
  fullName?: string;
  identityNumber?: string;
  dateOfBirth?: string;
  street?: string;
  city?: string;
  province?: string;
  country?: string;
};

/** Call DocumentAgent via IdentityService to OCR the document. */
export async function ocrIdentityDocument(document: File): Promise<OcrIdentityResult> {
  const env = getClientEnv();
  const fd = new FormData();
  fd.append("document", document);
  const correlationId = globalThis.crypto?.randomUUID?.() ?? `cid-${Date.now()}`;
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/public/registration/ocr-identity-document`, {
    method: "POST",
    body: fd,
    headers: { "X-Correlation-Id": correlationId },
    cache: "no-store",
  });
  if (!res.ok) {
    throw await parseJsonError(res);
  }
  return (await res.json()) as OcrIdentityResult;
}

