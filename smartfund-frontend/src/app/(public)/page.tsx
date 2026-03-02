import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const session = await getSession();
  if (session?.user) {
    redirect("/dashboard");
  }
  redirect("/auth/signin");
}
