import { getClientEnv } from "@/lib/env/client";
import { ApiError } from "@/lib/api/errors";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";

export type FaceLoginVerifyResponse = {
  assertion: string;
  expiresInSeconds: number;
};

async function parseJsonError(res: Response, fallback: string): Promise<ApiError> {
  let message = fallback;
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

export async function verifyFaceLogin(userName: string, imageBase64: string): Promise<FaceLoginVerifyResponse> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/login/verify`, {
    method: "POST",
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    body: JSON.stringify({ userName, imageBase64 }),
  });

  if (!res.ok) {
    throw await parseJsonError(res, "Face login verification failed.");
  }

  return res.json() as Promise<FaceLoginVerifyResponse>;
}

export async function completeFaceLogin(assertion: string): Promise<void> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/public/account/face-login`, {
    method: "POST",
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    credentials: "include",
    body: JSON.stringify({ assertion }),
  });

  if (!res.ok) {
    throw await parseJsonError(res, "Face login completion failed.");
  }
}
