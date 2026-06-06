"use client";

import { useCallback, useState } from "react";
import Link from "next/link";
import { signIn } from "next-auth/react";
import { Loader2, ScanFace } from "lucide-react";
import { useTranslations } from "next-intl";
import { FaceCapture } from "@/components/auth/FaceCapture";
import { ApiError } from "@/lib/api/errors";
import { completeFaceLogin, verifyFaceLogin } from "@/lib/api/face-login";

export default function FaceSignInPage() {
  const t = useTranslations("AuthFaceLogin");
  const tSignIn = useTranslations("AuthSignIn");
  const [userName, setUserName] = useState("");
  const [imageBase64, setImageBase64] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = useCallback(async () => {
    const trimmedUserName = userName.trim();
    if (!trimmedUserName) {
      setError(t("usernameRequired"));
      return;
    }
    if (!imageBase64) {
      setError(t("captureRequired"));
      return;
    }

    setIsSubmitting(true);
    setError(null);
    try {
      const verifyResult = await verifyFaceLogin(trimmedUserName, imageBase64);
      await completeFaceLogin(verifyResult.assertion);
      await signIn("abp", { callbackUrl: "/dashboard" });
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message || t("failed"));
      } else {
        setError(t("failed"));
      }
    } finally {
      setIsSubmitting(false);
    }
  }, [imageBase64, t, userName]);

  return (
    <div className="mx-auto flex min-h-[calc(100vh-6rem)] max-w-md items-center justify-center px-4">
      <div className="w-full rounded-xl border bg-white p-8 shadow-sm">
        <div className="mb-6 text-center">
          <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-slate-100">
            <ScanFace className="h-6 w-6 text-slate-700" />
          </div>
          <h1 className="mt-4 text-2xl font-semibold text-slate-900">{t("title")}</h1>
          <p className="mt-2 text-sm text-slate-600">{t("subtitle")}</p>
        </div>

        <div className="space-y-4">
          <div>
            <label htmlFor="face-login-username" className="mb-1 block text-[11px] font-semibold uppercase text-slate-500">
              {t("usernameLabel")}
            </label>
            <input
              id="face-login-username"
              value={userName}
              onChange={(e) => setUserName(e.target.value)}
              disabled={isSubmitting}
              className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none ring-slate-300 focus:ring-1 text-black"
              autoComplete="username"
            />
          </div>

          <FaceCapture
            disabled={isSubmitting}
            captureLabel={t("capture")}
            retryLabel={t("retryCapture")}
            cameraUnavailableLabel={t("cameraUnavailable")}
            cameraErrorLabel={t("cameraError")}
            onCapture={setImageBase64}
          />

          {error ? (
            <div className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</div>
          ) : null}

          <button
            type="button"
            onClick={() => void handleSubmit()}
            disabled={isSubmitting}
            className="flex w-full items-center justify-center gap-2 rounded-md bg-slate-900 px-4 py-2.5 text-sm font-medium text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {isSubmitting ? <Loader2 className="h-4 w-4 animate-spin" /> : null}
            {isSubmitting ? t("submitting") : t("submit")}
          </button>

          <div className="flex flex-col gap-2 text-center text-sm text-slate-600">
            <Link href="/auth/signin" className="font-medium text-slate-900 hover:underline">
              {t("usePassword")}
            </Link>
            <span>
              {tSignIn("noAccount")}{" "}
              <Link href="/auth/register" className="font-medium text-slate-900 hover:underline">
                {tSignIn("signUp")}
              </Link>
            </span>
          </div>
        </div>
      </div>
    </div>
  );
}
