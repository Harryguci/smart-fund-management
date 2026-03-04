import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";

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
  redirect("/auth/signin");
}
