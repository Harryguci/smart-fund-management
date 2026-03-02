import { AppShell } from "@/components/layout/app-shell";
import { requireSession } from "@/lib/auth/session";

type ProtectedLayoutProps = {
  children: React.ReactNode;
};

export const dynamic = "force-dynamic";

export default async function ProtectedLayout({ children }: ProtectedLayoutProps) {
  await requireSession();
  return <AppShell>{children}</AppShell>;
}
