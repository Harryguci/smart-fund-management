"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getRoles, type RoleDto } from "@/lib/identity/iam-api";

export default function RolesPage() {
  const router = useRouter();
  const [selectedRole, setSelectedRole] = useState<RoleDto | null>(null);
  const { data: session } = useSession();
  const accessToken = (session as any)?.accessToken as string | undefined;

  const { data, isLoading, isError } = useQuery({
    queryKey: ["iam-roles", accessToken],
    queryFn: () => getRoles(accessToken),
    enabled: !!accessToken,
  });

  useEffect(() => {
    if (selectedRole) {
      const target = `/admin/iam/roles/${selectedRole.id}` as Route;
      router.push(target);
    }
  }, [selectedRole, router]);

  if (isLoading) {
    return <div className="p-6 text-sm text-muted-foreground">Loading roles...</div>;
  }

  if (isError || !data) {
    return <div className="p-6 text-sm text-red-500">Failed to load roles.</div>;
  }

  return (
    <div className="p-6 space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold">Roles &amp; Permissions</h1>
          <p className="text-sm text-muted-foreground">
            Manage SmartFund roles and their permissions.
          </p>
        </div>
      </div>

      <div className="border rounded-xl bg-card">
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b text-left text-muted-foreground">
              <th className="px-4 py-2">Name</th>
              <th className="px-4 py-2">Default</th>
              <th className="px-4 py-2">Public</th>
            </tr>
          </thead>
          <tbody>
            {data.items.map((role) => (
              <tr
                key={role.id}
                className="border-b last:border-0 hover:bg-accent/40 cursor-pointer"
                onClick={() => setSelectedRole(role)}
              >
                <td className="px-4 py-2">{role.name}</td>
                <td className="px-4 py-2">{role.isDefault ? "Yes" : "No"}</td>
                <td className="px-4 py-2">{role.isPublic ? "Yes" : "No"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

