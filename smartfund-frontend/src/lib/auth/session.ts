import { getServerSession } from "next-auth";
import { redirect } from "next/navigation";
import { getAuthOptions } from "@/lib/auth/options";

export async function getSession() {
  return getServerSession(getAuthOptions());
}

export async function requireSession() {
  const session = await getSession();
  if (!session?.user) {
    redirect("/auth/signin");
  }
  return session;
}

export async function requireFinanceSession() {
  const session = await requireSession();
  const roles = (session.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = Array.isArray(roles)
    ? roles.some((role) => role === "FinanceSpecialist" || role === "Backoffice")
    : false;

  if (!hasFinanceRole) {
    redirect("/dashboard");
  }

  return session;
}
