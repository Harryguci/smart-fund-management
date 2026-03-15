"use client";

import { useState } from "react";
import { useParams, useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
  getRole,
  getRolePermissions,
  updateRolePermissions,
  searchUsers,
  getUserRoles,
  updateUserRoles,
  type PermissionGroupResult,
  type UserSummaryDto,
} from "@/lib/identity/iam-api";
import { usePermissions } from "@/lib/auth/permissions";

type TabKey = "overview" | "permissions" | "members";

export default function RoleDetailPage() {
  const params = useParams();
  const router = useRouter();
  const { data: session } = useSession();
  const { hasPermission } = usePermissions();
  const accessToken = (session as any)?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  const roleId = typeof params?.roleId === "string" ? params.roleId : "";

  const [activeTab, setActiveTab] = useState<TabKey>("permissions");
  const [searchTerm, setSearchTerm] = useState("");
  const [selectedUser, setSelectedUser] = useState<UserSummaryDto | null>(null);

  const { data: role, isLoading: isLoadingRole, isError: isRoleError } = useQuery({
    queryKey: ["iam-role", roleId, accessToken],
    queryFn: () => getRole(roleId, accessToken),
    enabled: !!accessToken && !!roleId,
  });

  const {
    data: permissionGroups,
    isLoading: isLoadingPermissions,
    isError: isPermissionsError,
  } = useQuery({
    queryKey: ["iam-role-permissions", roleId, accessToken],
    queryFn: async () => {
      const res = await getRolePermissions(roleId, accessToken);
      return res.groups;
    },
    enabled: !!accessToken && !!roleId,
  });

  const { data: usersSearch } = useQuery({
    queryKey: ["iam-users-search", searchTerm, accessToken],
    queryFn: () => searchUsers(searchTerm, accessToken),
    enabled: !!accessToken && searchTerm.trim().length >= 2,
  });

  const { data: userRoles } = useQuery({
    queryKey: ["iam-role-memberships", selectedUser?.id, accessToken],
    queryFn: () => getUserRoles(selectedUser!.id, accessToken),
    enabled: !!accessToken && !!selectedUser?.id,
  });

  const permissionsMutation = useMutation({
    mutationFn: (groups: PermissionGroupResult[]) =>
      updateRolePermissions(
        roleId,
        {
          permissions: groups.flatMap((g) =>
            g.permissions.map((p) => ({ name: p.name, isGranted: p.isGranted })),
          ),
        },
        accessToken,
      ),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["iam-role-permissions", roleId] });
    },
  });

  const userRolesMutation = useMutation({
    mutationFn: (roles: string[]) => updateUserRoles(selectedUser!.id, roles, accessToken),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["iam-role-memberships", selectedUser?.id] });
    },
  });

  if (!hasPermission("SmartFund.Compliance.Risk")) {
    return (
      <div className="p-6 text-sm text-red-500">
        You do not have permission to manage roles and permissions.
      </div>
    );
  }

  if (isLoadingRole || !role) {
    return <div className="p-6 text-sm text-muted-foreground">Loading role...</div>;
  }

  if (isRoleError) {
    return (
      <div className="p-6 text-sm text-red-500">
        Failed to load role.{" "}
        <button
          type="button"
          className="underline"
          onClick={() => router.push("/admin/iam/roles" as Route)}
        >
          Back to roles
        </button>
      </div>
    );
  }

  const handleTogglePermission = (groupName: string, permName: string) => {
    if (!permissionGroups) return;
    const updated: PermissionGroupResult[] = permissionGroups.map((g) => {
      if (g.name !== groupName) return g;
      return {
        ...g,
        permissions: g.permissions.map((p) =>
          p.name === permName ? { ...p, isGranted: !p.isGranted } : p,
        ),
      };
    });
    permissionsMutation.mutate(updated);
  };

  const handleGrantAllInGroup = (groupName: string, isGranted: boolean) => {
    if (!permissionGroups) return;
    const updated: PermissionGroupResult[] = permissionGroups.map((g) => {
      if (g.name !== groupName) return g;
      return {
        ...g,
        permissions: g.permissions.map((p) => ({ ...p, isGranted })),
      };
    });
    permissionsMutation.mutate(updated);
  };

  const users = usersSearch?.items ?? [];
  const currentUserRoles = userRoles ?? [];

  const isUserInRole = (roleName: string) =>
    currentUserRoles.some((r) => r.toLowerCase() === roleName.toLowerCase());

  const toggleUserInRole = (roleName: string) => {
    const next = isUserInRole(roleName)
      ? currentUserRoles.filter((r) => r.toLowerCase() !== roleName.toLowerCase())
      : [...currentUserRoles, roleName];
    userRolesMutation.mutate(next);
  };

  return (
    <div className="p-6 space-y-4">
      <button
        type="button"
        className="text-xs text-muted-foreground hover:underline"
        onClick={() => router.push("/admin/iam/roles" as Route)}
      >
        ← Back to roles
      </button>

      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold">{role.name}</h1>
          <p className="text-xs text-muted-foreground mt-1">Role ID: {role.id}</p>
        </div>
      </div>

      <div className="flex gap-4 border-b border-border text-sm">
        <button
          type="button"
          onClick={() => setActiveTab("permissions")}
          className={`pb-2 ${
            activeTab === "permissions"
              ? "border-b-2 border-primary text-primary"
              : "text-muted-foreground"
          }`}
        >
          Permissions
        </button>
        <button
          type="button"
          onClick={() => setActiveTab("members")}
          className={`pb-2 ${
            activeTab === "members"
              ? "border-b-2 border-primary text-primary"
              : "text-muted-foreground"
          }`}
        >
          Members
        </button>
      </div>

      {activeTab === "permissions" && (
        <div className="space-y-4">
          {isLoadingPermissions && (
            <div className="text-sm text-muted-foreground">Loading permissions...</div>
          )}
          {isPermissionsError && (
            <div className="text-sm text-red-500">Failed to load permissions.</div>
          )}
          {permissionGroups?.map((group) => (
            <div key={group.name} className="border rounded-xl p-4 bg-card space-y-2">
              <div className="flex items-center justify-between">
                <div className="font-medium">
                  {group.displayName ?? group.name}
                </div>
                <div className="flex gap-2 text-xs">
                  <button
                    type="button"
                    className="px-2 py-1 rounded-md border text-muted-foreground hover:bg-accent"
                    onClick={() => handleGrantAllInGroup(group.name, true)}
                  >
                    Grant all
                  </button>
                  <button
                    type="button"
                    className="px-2 py-1 rounded-md border text-muted-foreground hover:bg-accent"
                    onClick={() => handleGrantAllInGroup(group.name, false)}
                  >
                    Revoke all
                  </button>
                </div>
              </div>
              <div className="grid gap-2 md:grid-cols-2">
                {group.permissions.map((perm) => (
                  <label key={perm.name} className="flex items-center gap-2 text-sm">
                    <input
                      type="checkbox"
                      className="h-3 w-3"
                      checked={perm.isGranted}
                      onChange={() => handleTogglePermission(group.name, perm.name)}
                    />
                    <span>{perm.displayName ?? perm.name}</span>
                  </label>
                ))}
              </div>
            </div>
          ))}
        </div>
      )}

      {activeTab === "members" && (
        <div className="space-y-4">
          <div className="flex gap-2">
            <input
              type="text"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Search users by email or username..."
              className="flex-1 rounded-md border px-3 py-2 text-sm bg-background"
            />
          </div>
          {users.length > 0 && (
            <div className="border rounded-xl bg-card">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b text-left text-muted-foreground">
                    <th className="px-4 py-2">User</th>
                    <th className="px-4 py-2">Email</th>
                    <th className="px-4 py-2">In Role</th>
                  </tr>
                </thead>
                <tbody>
                  {users.map((user) => (
                    <tr
                      key={user.id}
                      className="border-b last:border-0 hover:bg-accent/40 cursor-pointer"
                      onClick={() => setSelectedUser(user)}
                    >
                      <td className="px-4 py-2">{user.userName}</td>
                      <td className="px-4 py-2">{user.email}</td>
                      <td className="px-4 py-2">
                        {selectedUser?.id === user.id && isUserInRole(role.name)
                          ? "Yes"
                          : selectedUser?.id === user.id
                          ? "No"
                          : "-"}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {selectedUser && (
            <div className="border rounded-xl bg-card p-4 space-y-2">
              <div className="font-medium text-sm">
                Roles for {selectedUser.userName}
              </div>
              <button
            type="button"
            className="px-2 py-1 rounded-md border text-xs text-muted-foreground hover:bg-accent"
            onClick={() => toggleUserInRole(role.name)}
              >
                {isUserInRole(role.name) ? "Remove from this role" : "Add to this role"}
              </button>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

