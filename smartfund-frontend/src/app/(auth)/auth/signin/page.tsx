"use client";

import { useEffect, useRef } from "react";
import { signIn, useSession } from "next-auth/react";
import { usePathname, useRouter } from "next/navigation";

export default function SignInPage() {
  const router = useRouter();
  const pathname = usePathname();
  const { status } = useSession();
  const redirectedRef = useRef(false);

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

  return (
    <div className="mx-auto flex min-h-[calc(100vh-6rem)] max-w-md items-center justify-center">
      <div className="w-full rounded-xl border bg-white p-8 shadow-sm">
        <h1 className="text-2xl font-semibold">Sign in to SFMS</h1>
        <p className="mt-2 text-sm text-slate-600">
          Continue with your IdentityService account.
        </p>
        <button
          type="button"
          onClick={() => signIn("abp", { callbackUrl: "/dashboard" })}
          className="mt-6 w-full rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800"
        >
          Sign in with ABP Identity
        </button>
      </div>
    </div>
  );
}
