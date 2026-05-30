"use client";

import { useCallback, useEffect, useRef, useState, Suspense } from "react";
import { signIn, useSession } from "next-auth/react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import Link from "next/link";
import { Loader2 } from "lucide-react";
import { useTranslations } from "next-intl";

function SignInNotices({
  isRegistered,
  isSpecialistPending,
  t,
}: {
  isRegistered: boolean;
  isSpecialistPending: boolean;
  t: ReturnType<typeof useTranslations<"AuthSignIn">>;
}) {
  if (!isRegistered && !isSpecialistPending) return null;

  return (
    <>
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
    </>
  );
}

function SignInStatusCard({
  title,
  hint,
  children,
}: {
  title: string;
  hint?: string;
  children?: React.ReactNode;
}) {
  return (
    <div className="mx-auto flex min-h-[calc(100vh-6rem)] max-w-md items-center justify-center px-4">
      <div className="w-full rounded-xl border bg-white p-8 shadow-sm">
        <div className="flex flex-col items-center text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-slate-100">
            <Loader2 className="h-6 w-6 animate-spin text-slate-700" aria-hidden />
          </div>
          <h1 className="mt-5 text-lg font-semibold text-slate-900">{title}</h1>
          {hint ? <p className="mt-2 text-sm text-slate-600">{hint}</p> : null}
        </div>
        {children}
      </div>
    </div>
  );
}

function SignInForm() {
  const t = useTranslations("AuthSignIn");
  const tCommon = useTranslations("Common");
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const { status } = useSession();
  const redirectedRef = useRef(false);
  const ssoStartedRef = useRef(false);
  const [isRedirecting, setIsRedirecting] = useState(false);
  const registered = searchParams.get("registered");
  const isRegistered = registered === "true";
  const isSpecialistPending = registered === "specialist-pending";
  const hasNotice = isRegistered || isSpecialistPending;
  const rawError = searchParams.get("error");
  // NextAuth GET /api/auth/signin/abp sets error=abp (provider id fallback) — not a real failure.
  const error = rawError && rawError !== "abp" ? rawError : null;

  const startSso = useCallback(() => {
    if (ssoStartedRef.current) return;
    ssoStartedRef.current = true;
    setIsRedirecting(true);
    void signIn("abp", { callbackUrl: "/dashboard" });
  }, []);

  const handleRetry = useCallback(() => {
    ssoStartedRef.current = false;
    setIsRedirecting(false);
    startSso();
  }, [startSso]);

  useEffect(() => {
    if (typeof window !== "undefined" && sessionStorage.getItem("abp_logout_in_progress")) {
      sessionStorage.removeItem("abp_logout_in_progress");
    }
  }, []);

  useEffect(() => {
    if (status === "authenticated" && !redirectedRef.current) {
      redirectedRef.current = true;
      if (pathname !== "/dashboard") {
        setTimeout(() => router.replace("/dashboard"), 120);
      }
    }
  }, [pathname, router, status]);

  useEffect(() => {
    if (status !== "unauthenticated" || error) return;

    const delayMs = hasNotice ? 2500 : 300;
    const timer = window.setTimeout(startSso, delayMs);
    return () => window.clearTimeout(timer);
  }, [status, error, hasNotice, startSso]);

  if (status === "loading") {
    return <SignInStatusCard title={t("checkingSession")} />;
  }

  if (status === "authenticated") {
    return <SignInStatusCard title={t("redirectingDashboard")} />;
  }

  if (error) {
    return (
      <div className="mx-auto flex min-h-[calc(100vh-6rem)] max-w-md items-center justify-center px-4">
        <div className="w-full rounded-xl border bg-white p-8 shadow-sm">
          <SignInNotices isRegistered={isRegistered} isSpecialistPending={isSpecialistPending} t={t} />
          <div className="rounded-md border border-red-200 bg-red-50 p-4 text-sm text-red-800">
            <span className="font-semibold">{tCommon("error")}:</span> {error}
            <p className="mt-2 text-xs text-red-700">{t("errorHint")}</p>
          </div>
          <h1 className="mt-6 text-2xl font-semibold">{t("title")}</h1>
          <p className="mt-2 text-sm text-slate-600">{t("subtitle")}</p>
          <button
            type="button"
            onClick={handleRetry}
            disabled={isRedirecting}
            className="mt-6 w-full rounded-md bg-slate-900 px-4 py-2.5 text-sm font-medium text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {isRedirecting ? t("redirecting") : t("retry")}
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

  return (
    <SignInStatusCard title={t("redirecting")} hint={t("redirectingHint")}>
      {(isRegistered || isSpecialistPending) && (
        <div className="mt-6">
          <SignInNotices isRegistered={isRegistered} isSpecialistPending={isSpecialistPending} t={t} />
        </div>
      )}
      <div className="mt-6 text-center text-sm text-slate-600">
        {t("noAccount")}{" "}
        <Link href="/auth/register" className="font-medium text-slate-900 hover:underline">
          {t("signUp")}
        </Link>
      </div>
    </SignInStatusCard>
  );
}

function SignInLoading() {
  const t = useTranslations("AuthSignIn");
  return <SignInStatusCard title={t("checkingSession")} />;
}

export default function SignInPage() {
  return (
    <Suspense fallback={<SignInLoading />}>
      <SignInForm />
    </Suspense>
  );
}
