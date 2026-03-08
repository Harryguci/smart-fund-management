import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";
import Link from "next/link";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const session = await getSession();
  const roles = (session?.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = Array.isArray(roles)
    ? roles.some((role) => role === "FinanceSpecialist" || role === "Backoffice")
    : false;

  if (session?.user) {
    redirect(hasFinanceRole ? "/admin" : "/dashboard");
  }

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-slate-50">
      <div className="w-full max-w-md space-y-8 rounded-xl bg-white p-10 shadow-lg text-center">
        <div>
          <h2 className="mt-6 text-3xl font-extrabold text-slate-900">
            Welcome to SmartFund
          </h2>
          <p className="mt-2 text-sm text-slate-600">
            Manage your investments directly from our secure portal.
          </p>
        </div>
        <div className="mt-8 flex flex-col gap-4">
          <Link href={"/auth/signin" as any} className="w-full h-10 inline-flex items-center justify-center rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white shadow hover:bg-slate-800 transition-colors">
            Sign In
          </Link>
          <Link href={"/auth/register" as any} className="w-full h-10 inline-flex items-center justify-center rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 shadow-sm hover:bg-slate-50 transition-colors">
            Create an Account
          </Link>
        </div>
      </div>
    </div>
  );
}
