import { getServerSession } from "next-auth";
import { redirect } from "next/navigation";
import { getAuthOptions } from "@/lib/auth/options";
import { canAccessAdminConsole } from "@/lib/auth/portal-roles";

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
  const hasFinanceRole = canAccessAdminConsole(roles);

  if (!hasFinanceRole) {
    redirect("/dashboard");
  }

  return session;
}
