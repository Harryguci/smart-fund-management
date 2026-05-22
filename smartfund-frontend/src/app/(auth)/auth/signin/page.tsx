"use client";

import { useCallback, useEffect, useRef, useState, Suspense } from "react";
import { signIn, useSession } from "next-auth/react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import Link from "next/link";
import { useTranslations } from "next-intl";

function SignInForm() {
  const t = useTranslations("AuthSignIn");
  const tCommon = useTranslations("Common");
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const { status } = useSession();
  const redirectedRef = useRef(false);
  const [isRedirecting, setIsRedirecting] = useState(false);
  const registered = searchParams.get("registered");
  const isRegistered = registered === "true";
  const isSpecialistPending = registered === "specialist-pending";
  const rawError = searchParams.get("error");
  // NextAuth GET /api/auth/signin/abp sets error=abp (provider id fallback) — not a real failure.
  const error =
    rawError && rawError !== "abp" ? rawError : null;

  useEffect(() => {
    if (typeof window !== "undefined" && sessionStorage.getItem("abp_logout_in_progress")) {
      sessionStorage.removeItem("abp_logout_in_progress");
    }
    if (status === "authenticated" && !redirectedRef.current) {
      redirectedRef.current = true;
      if (pathname !== "/dashboard") {
        setTimeout(() => router.replace("/dashboard"), 120);
      }
    }
  }, [pathname, router, status]);

  const handleSignIn = useCallback(() => {
    setIsRedirecting(true);
    void signIn("abp", { callbackUrl: "/dashboard" });
  }, []);

  const isLoading = status === "loading" || isRedirecting;

  return (
    <div className="mx-auto flex min-h-[calc(100vh-6rem)] max-w-md items-center justify-center">
      <div className="w-full rounded-xl border bg-white p-8 shadow-sm">
        {isRegistered && (
          <div className="mb-6 rounded-md border border-green-200 bg-green-50 p-4 text-sm text-green-800">
            {t("registeredSuccess")}
          </div>
        )}
        {isSpecialistPending && (
          <div className="mb-6 rounded-md border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
            {t("specialistPending")}
          </div>
        )}
        {error && (
          <div className="mb-6 rounded-md border border-red-200 bg-red-50 p-4 text-sm text-red-800">
            <span className="font-semibold">{tCommon("error")}:</span> {error}
            <p className="mt-2 text-xs text-red-700">
              Clear cookies for this site or use a private window, then try again.
            </p>
          </div>
        )}
        <h1 className="text-2xl font-semibold">{t("title")}</h1>
        <p className="mt-2 text-sm text-slate-600">{t("subtitle")}</p>

        <button
          type="button"
          onClick={handleSignIn}
          disabled={isLoading}
          className="mt-6 w-full rounded-md bg-slate-900 px-4 py-2.5 text-sm font-medium text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
        >
          {isLoading ? t("loading") : t("button")}
        </button>

        <div className="mt-6 text-center text-sm text-slate-600">
          {t("noAccount")}{" "}
          <Link href="/auth/register" className="font-medium text-slate-900 hover:underline">
            {t("signUp")}
          </Link>
        </div>
      </div>
    </div>
  );
}

function SignInLoading() {
  const t = useTranslations("AuthSignIn");
  return <div className="flex h-screen items-center justify-center">{t("loading")}</div>;
}

export default function SignInPage() {
  return (
    <Suspense fallback={<SignInLoading />}>
      <SignInForm />
    </Suspense>
  );
}
