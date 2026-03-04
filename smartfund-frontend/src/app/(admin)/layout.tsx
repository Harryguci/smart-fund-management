import { AdminShell } from "@/components/layout/admin-shell";
import { requireFinanceSession } from "@/lib/auth/session";

type AdminLayoutProps = {
  children: React.ReactNode;
};

export const dynamic = "force-dynamic";

export default async function AdminLayout({ children }: AdminLayoutProps) {
  await requireFinanceSession();
  return <AdminShell>{children}</AdminShell>;
}

