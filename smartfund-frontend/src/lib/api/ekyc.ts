import { getClientEnv } from "@/lib/env/client";
import { ApiError } from "@/lib/api/errors";

async function parseJsonError(res: Response): Promise<ApiError> {
  let message = `Request failed (${res.status})`;
  let code: string | undefined;
  try {
    const payload = (await res.json()) as {
      error?: string | { message?: string; code?: string };
      title?: string;
      status?: number;
    };
    if (typeof payload.error === "string") {
      message = payload.error;
    } else if (payload.error && typeof payload.error === "object") {
      if (payload.error.message) message = payload.error.message;
      if (payload.error.code) code = payload.error.code;
    } else if (res.status === 400 && payload.title === "Bad Request") {
      message = "The upload request was rejected by the server.";
      code = "invalid_request";
    }
  } catch {
    // ignore
  }
  return new ApiError(message, res.status, code);
}

const MAX_REGISTRATION_DOCUMENT_BYTES = 12 * 1024 * 1024;

async function readFileAsBase64(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const result = reader.result;
      if (typeof result !== "string") {
        reject(new Error("Failed to read file"));
        return;
      }
      const commaIndex = result.indexOf(",");
      resolve(commaIndex >= 0 ? result.slice(commaIndex + 1) : result);
    };
    reader.onerror = () => reject(reader.error ?? new Error("Failed to read file"));
    reader.readAsDataURL(file);
  });
}

export type RegistrationOcrData = {
  fullName: string;
  identityNumber: string;
  dateOfBirth?: string | null;
  street: string;
  city: string;
  province: string;
  postalCode: string;
  country: string;
};

export type RegistrationSession = {
  id: string;
  status: "Draft" | "DocumentReviewed" | "FaceVerificationInProgress" | "Verified" | "Completed" | "Failed";
  ocrData: RegistrationOcrData;
  documentFaceDetected: boolean;
  faceVerified: boolean;
  bestSimilarityScore?: number | null;
  activeTrackerId?: string | null;
  requiredDirections: string[];
  completedDirections: string[];
  successfulCaptureCount: number;
  canComplete: boolean;
  completionToken?: string | null;
};

export type TrackerStartResult = {
  trackerId: string;
  session: RegistrationSession;
};

export type TrackerFeedResult = {
  matched: boolean;
  similarityScore: number;
  direction: string;
  session: RegistrationSession;
  message?: string | null;
};

async function expectJson<T>(res: Response): Promise<T> {
  if (!res.ok) {
    throw await parseJsonError(res);
  }
  return (await res.json()) as T;
}

export async function createRegistrationSession(): Promise<RegistrationSession> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
    },
    body: "{}",
    cache: "no-store",
  });
  return expectJson<RegistrationSession>(res);
}

const registrationUploadErrorCodes = new Set([
  "document_required",
  "face_not_detected",
  "file_too_large",
  "invalid_request",
  "session_not_found",
]);

export type RegistrationUploadErrorCode =
  | "document_required"
  | "face_not_detected"
  | "file_too_large"
  | "invalid_request"
  | "session_not_found";

export function isRegistrationUploadErrorCode(code: string | undefined): code is RegistrationUploadErrorCode {
  return code !== undefined && registrationUploadErrorCodes.has(code);
}

export async function uploadRegistrationDocument(sessionId: string, document: File): Promise<RegistrationSession> {
  if (document.size > MAX_REGISTRATION_DOCUMENT_BYTES) {
    throw new ApiError("The identity document must be 12 MB or smaller.", 400, "file_too_large");
  }

  const env = getClientEnv();
  const dataBase64 = await readFileAsBase64(document);
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session/${sessionId}/document`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
    },
    body: JSON.stringify({
      fileName: document.name,
      contentType: document.type || "application/octet-stream",
      dataBase64,
    }),
    cache: "no-store",
  });
  return expectJson<RegistrationSession>(res);
}

export async function updateRegistrationSession(sessionId: string, body: RegistrationOcrData): Promise<RegistrationSession> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session/${sessionId}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
    cache: "no-store",
  });
  return expectJson<RegistrationSession>(res);
}

export async function startRegistrationTracker(sessionId: string): Promise<TrackerStartResult> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session/${sessionId}/tracker/start`, {
    method: "POST",
    cache: "no-store",
  });
  return expectJson<TrackerStartResult>(res);
}

export async function feedRegistrationTracker(
  sessionId: string,
  trackerId: string,
  body: { direction: string; imageBase64: string },
): Promise<TrackerFeedResult> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session/${sessionId}/tracker/feed`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      "X-Tracker-Id": trackerId,
    },
    body: JSON.stringify(body),
    cache: "no-store",
  });
  return expectJson<TrackerFeedResult>(res);
}

export async function stopRegistrationTracker(sessionId: string, trackerId: string): Promise<void> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session/${sessionId}/tracker/${trackerId}`, {
    method: "DELETE",
    cache: "no-store",
  });
  if (!res.ok) {
    throw await parseJsonError(res);
  }
}

export async function completeRegistrationSession(sessionId: string): Promise<{ completionToken: string; session: RegistrationSession }> {
  const env = getClientEnv();
  const res = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/ekyc/registration/session/${sessionId}/complete`, {
    method: "POST",
    cache: "no-store",
  });
  return expectJson<{ completionToken: string; session: RegistrationSession }>(res);
}
