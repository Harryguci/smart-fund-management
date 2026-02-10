"use client";

import { signIn, getProviders, useSession } from "next-auth/react";
import { useSearchParams, useRouter } from "next/navigation";
import Link from "next/link";
import { useEffect, useState, Suspense, useRef } from "react";

interface Provider {
  id: string;
  name: string;
  type: string;
}

function SignInContent() {
  const { status } = useSession();
  const router = useRouter();
  const searchParams = useSearchParams();
  // Default to /dashboard instead of / to avoid extra redirect
  const callbackUrl = searchParams.get("callbackUrl") || "/dashboard";
  const error = searchParams.get("error");
  const [providers, setProviders] = useState<Record<string, Provider> | null>(
    null,
  );
  const [isLoading, setIsLoading] = useState(false);
  const redirectingRef = useRef(false);

  // Redirect if already authenticated - prevent redirect loops
  useEffect(() => {
    if (status === "authenticated" && !redirectingRef.current) {
      redirectingRef.current = true;
      // Immediately redirect - no delay needed
      router.replace(callbackUrl);
    }
  }, [status, router, callbackUrl]);

  useEffect(() => {
    getProviders().then(setProviders);
  }, []);

  const handleSignIn = async (providerId: string) => {
    setIsLoading(true);
    await signIn(providerId, { callbackUrl });
  };

  // Show loading while checking session or if already authenticated
  if (status === "loading" || status === "authenticated") {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
        <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
          <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-blue-600"></div>
          <span>
            {status === "authenticated" ? "Redirecting..." : "Loading..."}
          </span>
        </div>
      </div>
    );
  }

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
      <div className="w-full max-w-md px-8">
        <div className="mb-8 text-center">
          <div className="mx-auto mb-4 h-16 w-16 rounded-2xl bg-gradient-to-br from-blue-600 to-indigo-600 flex items-center justify-center shadow-xl">
            <span className="text-white font-bold text-2xl">SF</span>
          </div>
          <h1 className="text-2xl font-bold text-gray-900 dark:text-white">
            Sign in to SmartFund
          </h1>
          <p className="mt-2 text-sm text-gray-600 dark:text-gray-400">
            Investor Portal
          </p>
        </div>

        {error && (
          <div className="mb-6 rounded-lg bg-red-50 dark:bg-red-900/20 p-4 text-sm text-red-600 dark:text-red-400">
            {error === "OAuthSignin" &&
              "Error starting the OAuth sign-in flow. Please check that the Identity Service is running."}
            {error === "OAuthCallback" &&
              "Error during OAuth callback. Please try again."}
            {error === "OAuthCreateAccount" && "Could not create user account."}
            {error === "Callback" && "Error during callback. Please try again."}
            {error === "AccessDenied" &&
              "Access denied. You do not have permission to sign in."}
            {error === "Verification" &&
              "The verification link has expired or has already been used."}
            {![
              "OAuthSignin",
              "OAuthCallback",
              "OAuthCreateAccount",
              "Callback",
              "AccessDenied",
              "Verification",
            ].includes(error) && `Authentication error: ${error}`}
          </div>
        )}

        <div className="space-y-4">
          {providers ? (
            Object.values(providers).map((provider) => (
              <button
                key={provider.id}
                onClick={() => handleSignIn(provider.id)}
                disabled={isLoading}
                className="w-full flex items-center justify-center gap-3 rounded-lg bg-blue-600 px-4 py-3 text-white font-medium hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:ring-offset-2 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
              >
                {isLoading ? (
                  <>
                    <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-white"></div>
                    <span>Signing in...</span>
                  </>
                ) : (
                  <span>Sign in with {provider.name}</span>
                )}
              </button>
            ))
          ) : (
            <div className="flex items-center justify-center py-4">
              <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-blue-600"></div>
            </div>
          )}
        </div>

        </div>

        <p className="mt-8 text-center text-sm text-gray-600 dark:text-gray-400">
          Don&apos;t have an account?{" "}
          <Link
            href="/auth/signup"
            className="font-medium text-blue-600 hover:text-blue-500"
          >
            Sign up
          </Link>
        </p>

        <p className="mt-4 text-center text-xs text-gray-500 dark:text-gray-400">
          By signing in, you agree to our Terms of Service and Privacy Policy.
        </p>
      </div>
    </div>
  );
}

export default function SignInPage() {
  return (
    <Suspense
      fallback={
        <div className="flex min-h-screen items-center justify-center">
          <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-blue-600"></div>
        </div>
      }
    >
      <SignInContent />
    </Suspense>
  );
}
