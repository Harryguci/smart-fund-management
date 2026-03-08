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
  console.log("DEBUG: Checking Finance Session. Roles:", roles, "User:", session.user);
  
  const hasFinanceRole = Array.isArray(roles)
    ? roles.some((role) => role === "FinanceSpecialist" || role === "Backoffice" || role.toLowerCase() === "admin")
    : false;

  console.log("DEBUG: hasFinanceRole:", hasFinanceRole);

  if (!hasFinanceRole) {
    redirect("/dashboard");
  }

  return session;
}
