"use client";

import { useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import type { Session } from "next-auth";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
  getRole,
  getRolePermissions,
  updateRolePermissions,
  getRoleMembers,
  type PermissionGroupResult,
  type RoleMemberDto,
} from "@/lib/identity/iam-api";
import { usePermissions } from "@/lib/auth/permissions";

type TabKey = "overview" | "permissions" | "members";

export default function RoleDetailPage() {
  const params = useParams();
  const router = useRouter();
  const { data: session } = useSession();
  const { hasPermission } = usePermissions();
  const accessToken = (session as (Session & { accessToken?: string }) | null)?.accessToken;
  const queryClient = useQueryClient();

  const roleId = typeof params?.roleId === "string" ? params.roleId : "";

  const [activeTab, setActiveTab] = useState<TabKey>("permissions");
  const [membersFilterInput, setMembersFilterInput] = useState("");
  const [membersFilter, setMembersFilter] = useState("");
  const [membersPageIndex, setMembersPageIndex] = useState(0);
  const membersPageSize = 10;

  const permissionsQueryKey = ["iam-role-permissions", roleId, accessToken] as const;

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
    queryKey: permissionsQueryKey,
    queryFn: async () => {
      const res = await getRolePermissions(roleId, accessToken);
      return res.groups;
    },
    enabled: !!accessToken && !!roleId,
  });

  useEffect(() => {
    const t = setTimeout(() => {
      setMembersPageIndex(0);
      setMembersFilter(membersFilterInput.trim());
    }, 300);

    return () => clearTimeout(t);
  }, [membersFilterInput]);

  const membersQueryKey = [
    "iam-role-members",
    roleId,
    accessToken,
    membersPageIndex,
    membersPageSize,
    membersFilter,
  ] as const;

  const {
    data: roleMembers,
    isLoading: isLoadingMembers,
    isError: isMembersError,
  } = useQuery({
    queryKey: membersQueryKey,
    queryFn: () =>
      getRoleMembers(
        roleId,
        {
          skipCount: membersPageIndex * membersPageSize,
          maxResultCount: membersPageSize,
          filter: membersFilter || undefined,
          sorting: "userName asc",
        },
        accessToken,
      ),
    enabled: !!accessToken && !!roleId && activeTab === "members",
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
    onMutate: async (updatedGroups) => {
      await queryClient.cancelQueries({ queryKey: permissionsQueryKey });
      const previousGroups = queryClient.getQueryData<PermissionGroupResult[]>(permissionsQueryKey);
      queryClient.setQueryData<PermissionGroupResult[]>(permissionsQueryKey, updatedGroups);
      return { previousGroups };
    },
    onError: (_err, _updatedGroups, context) => {
      if (context?.previousGroups) {
        queryClient.setQueryData<PermissionGroupResult[]>(permissionsQueryKey, context.previousGroups);
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: permissionsQueryKey });
    },
  });

  const membersTotalCount = roleMembers?.totalCount ?? 0;
  const membersItems: RoleMemberDto[] = roleMembers?.items ?? [];
  const membersTotalPages = Math.max(1, Math.ceil(membersTotalCount / membersPageSize));
  const canPrevMembers = membersPageIndex > 0;
  const canNextMembers = membersPageIndex + 1 < membersTotalPages;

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
                    disabled={permissionsMutation.isPending}
                    onClick={() => handleGrantAllInGroup(group.name, true)}
                  >
                    Grant all
                  </button>
                  <button
                    type="button"
                    className="px-2 py-1 rounded-md border text-muted-foreground hover:bg-accent"
                    disabled={permissionsMutation.isPending}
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
                      disabled={permissionsMutation.isPending}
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
              value={membersFilterInput}
              onChange={(e) => setMembersFilterInput(e.target.value)}
              placeholder="Filter members by username/email/name..."
              className="flex-1 rounded-md border px-3 py-2 text-sm bg-background"
            />
          </div>

          {isLoadingMembers && (
            <div className="text-sm text-muted-foreground">Loading members...</div>
          )}
          {isMembersError && (
            <div className="text-sm text-red-500">Failed to load role members.</div>
          )}

          <div className="border rounded-xl bg-card">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b text-left text-muted-foreground">
                  <th className="px-4 py-2">User</th>
                  <th className="px-4 py-2">Email</th>
                  <th className="px-4 py-2">Status</th>
                </tr>
              </thead>
              <tbody>
                {!isLoadingMembers && membersItems.length === 0 ? (
                  <tr className="border-b last:border-0">
                    <td className="px-4 py-3 text-muted-foreground" colSpan={3}>
                      No members found.
                    </td>
                  </tr>
                ) : (
                  membersItems.map((m) => (
                    <tr key={m.id} className="border-b last:border-0">
                      <td className="px-4 py-2">
                        <div className="font-medium">{m.userName ?? "-"}</div>
                        {(m.name || m.surname) && (
                          <div className="text-xs text-muted-foreground">
                            {[m.name, m.surname].filter(Boolean).join(" ")}
                          </div>
                        )}
                      </td>
                      <td className="px-4 py-2">{m.email ?? "-"}</td>
                      <td className="px-4 py-2">{m.isActive ? "Active" : "Inactive"}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>

          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <div>
              {membersTotalCount > 0
                ? `Showing ${membersPageIndex * membersPageSize + 1}-${Math.min(
                    (membersPageIndex + 1) * membersPageSize,
                    membersTotalCount,
                  )} of ${membersTotalCount}`
                : "Showing 0 results"}
            </div>
            <div className="flex items-center gap-2">
              <button
                type="button"
                className="px-2 py-1 rounded-md border hover:bg-accent disabled:opacity-50"
                disabled={!canPrevMembers}
                onClick={() => setMembersPageIndex((p) => Math.max(0, p - 1))}
              >
                Prev
              </button>
              <div>
                Page {membersPageIndex + 1} / {membersTotalPages}
              </div>
              <button
                type="button"
                className="px-2 py-1 rounded-md border hover:bg-accent disabled:opacity-50"
                disabled={!canNextMembers}
                onClick={() => setMembersPageIndex((p) => p + 1)}
              >
                Next
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

