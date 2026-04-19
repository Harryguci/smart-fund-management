"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import type { Session } from "next-auth";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
  Breadcrumb,
  Button,
  Card,
  Checkbox,
  Collapse,
  Divider,
  Flex,
  Input,
  List,
  Modal,
  Popconfirm,
  Skeleton,
  Space,
  Switch,
  Table,
  Tabs,
  Tag,
  Typography,
  message,
} from "antd";
import type { TabsProps } from "antd";
import type { ColumnsType } from "antd/es/table";
import { CopyOutlined } from "@ant-design/icons";
import {
  getRole,
  getRolePermissions,
  updateRolePermissions,
  getRoleMembers,
  getUserRoles,
  searchUsers,
  updateUserRoles,
  type PermissionGroupResult,
  type RoleMemberDto,
  type UserSummaryDto,
} from "@/lib/identity/iam-api";
import { usePermissions } from "@/lib/auth/permissions";

type TabKey = "overview" | "permissions" | "members";

type PermissionDraftMeta = {
  grantedCount: number;
  totalCount: number;
  changedCount: number;
};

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

  const [addMemberOpen, setAddMemberOpen] = useState(false);
  const [addMemberSearchInput, setAddMemberSearchInput] = useState("");
  const [addMemberSearch, setAddMemberSearch] = useState("");

  const [permissionSearch, setPermissionSearch] = useState("");
  const [showGrantedOnly, setShowGrantedOnly] = useState(false);
  const [showChangedOnly, setShowChangedOnly] = useState(false);

  const { data: role, isLoading: isLoadingRole, isError: isRoleError } = useQuery({
    queryKey: ["iam-role", roleId, accessToken],
    queryFn: () => getRole(roleId, accessToken),
    enabled: !!accessToken && !!roleId,
  });

  const roleName = role?.name;
  const permissionsQueryKey = ["iam-role-permissions", roleName, accessToken] as const;

  const [serverPermissionGroups, setServerPermissionGroups] = useState<PermissionGroupResult[] | null>(
    null,
  );
  const [draftPermissionGroups, setDraftPermissionGroups] = useState<PermissionGroupResult[] | null>(
    null,
  );
  const lastServerSignatureRef = useRef<string>("");

  const {
    data: permissionGroups,
    isLoading: isLoadingPermissions,
    isError: isPermissionsError,
  } = useQuery({
    queryKey: permissionsQueryKey,
    queryFn: async () => {
      const providerKey = roleName;
      if (!providerKey || !accessToken) throw new Error("Missing role name or token");
      const res = await fetch(
        `/api/permission-management/permissions?providerName=R&providerKey=${encodeURIComponent(providerKey)}`,
        {
          headers: { Authorization: `Bearer ${accessToken}` },
        }
      );
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const data = await res.json();
      return data.groups;
    },
    enabled: !!accessToken && !!roleName,
  });

  const serverSignature = useMemo(() => {
    if (!permissionGroups) return "";
    const parts: string[] = [];
    for (const g of permissionGroups) {
      parts.push(g.name);
      for (const p of g.permissions) parts.push(`${p.name}:${p.isGranted ? 1 : 0}`);
    }
    return parts.join("|");
  }, [permissionGroups]);

  const isDirty = useMemo(() => {
    if (!serverPermissionGroups || !draftPermissionGroups) return false;
    const serverMap = new Map<string, boolean>();
    for (const g of serverPermissionGroups) {
      for (const p of g.permissions) serverMap.set(`${g.name}::${p.name}`, !!p.isGranted);
    }
    for (const g of draftPermissionGroups) {
      for (const p of g.permissions) {
        const key = `${g.name}::${p.name}`;
        if ((serverMap.get(key) ?? false) !== !!p.isGranted) return true;
      }
    }
    return false;
  }, [serverPermissionGroups, draftPermissionGroups]);

  const changedKeys = useMemo(() => {
    if (!serverPermissionGroups || !draftPermissionGroups) return new Set<string>();
    const serverMap = new Map<string, boolean>();
    for (const g of serverPermissionGroups) {
      for (const p of g.permissions) serverMap.set(`${g.name}::${p.name}`, !!p.isGranted);
    }
    const changed = new Set<string>();
    for (const g of draftPermissionGroups) {
      for (const p of g.permissions) {
        const key = `${g.name}::${p.name}`;
        if ((serverMap.get(key) ?? false) !== !!p.isGranted) changed.add(key);
      }
    }
    return changed;
  }, [serverPermissionGroups, draftPermissionGroups]);

  const getGroupMeta = (groupName: string): PermissionDraftMeta => {
    const draftGroup = draftPermissionGroups?.find((g) => g.name === groupName);
    const serverGroup = serverPermissionGroups?.find((g) => g.name === groupName);
    const totalCount = draftGroup?.permissions.length ?? 0;
    const grantedCount = draftGroup?.permissions.filter((p) => p.isGranted).length ?? 0;
    let changedCount = 0;
    if (draftGroup && serverGroup) {
      const serverPermMap = new Map(serverGroup.permissions.map((p) => [p.name, !!p.isGranted]));
      for (const p of draftGroup.permissions) {
        if ((serverPermMap.get(p.name) ?? false) !== !!p.isGranted) changedCount += 1;
      }
    }
    return { grantedCount, totalCount, changedCount };
  };

  useEffect(() => {
    if (!permissionGroups) return;
    setServerPermissionGroups(permissionGroups);

    const serverChanged = serverSignature && serverSignature !== lastServerSignatureRef.current;
    const safeToResetDraft = !draftPermissionGroups || !isDirty;
    if (!draftPermissionGroups) {
      setDraftPermissionGroups(permissionGroups);
    } else if (serverChanged && safeToResetDraft) {
      setDraftPermissionGroups(permissionGroups);
    }
    lastServerSignatureRef.current = serverSignature;
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [permissionGroups, serverSignature]);

  useEffect(() => {
    const t = setTimeout(() => {
      setMembersPageIndex(0);
      setMembersFilter(membersFilterInput.trim());
    }, 300);

    return () => clearTimeout(t);
  }, [membersFilterInput]);

  useEffect(() => {
    const t = setTimeout(() => setAddMemberSearch(addMemberSearchInput.trim()), 300);
    return () => clearTimeout(t);
  }, [addMemberSearchInput]);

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
    mutationFn: async (groups: PermissionGroupResult[]) => {
      const providerKey = role?.name;
      if (!providerKey || !accessToken) throw new Error("Missing role name or token");
      const res = await fetch(
        `/api/permission-management/permissions?providerName=R&providerKey=${encodeURIComponent(providerKey)}`,
        {
          method: 'PUT',
          headers: {
            Authorization: `Bearer ${accessToken}`,
            'Content-Type': 'application/json',
          },
          body: JSON.stringify({
            permissions: groups.flatMap((g) =>
              g.permissions.map((p) => ({ name: p.name, isGranted: p.isGranted })),
            ),
          }),
        }
      );
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      return res.json();
    },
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

  const addMemberUsersQuery = useQuery({
    queryKey: ["iam-role-add-member-search", addMemberSearch, accessToken],
    queryFn: () => searchUsers(addMemberSearch, accessToken),
    enabled: !!accessToken && addMemberOpen && addMemberSearch.length >= 2,
  });

  const addMemberMutation = useMutation({
    mutationFn: async (user: UserSummaryDto) => {
      const name = role?.name;
      if (!name) throw new Error("Role not loaded");
      const current = await getUserRoles(user.id, accessToken);
      if (current.includes(name)) return { skipped: true as const };
      await updateUserRoles(user.id, [...current, name], accessToken);
      return { skipped: false as const };
    },
    onSuccess: (res) => {
      void queryClient.invalidateQueries({ queryKey: ["iam-role-members", roleId] });
      if (res.skipped) message.info("User already has this role.");
      else {
        message.success("Member added to role.");
        setAddMemberOpen(false);
        setAddMemberSearchInput("");
        setAddMemberSearch("");
      }
    },
    onError: () => {
      message.error("Failed to add member.");
    },
  });

  const removeMemberMutation = useMutation({
    mutationFn: async (userId: string) => {
      const name = role?.name;
      if (!name) throw new Error("Role not loaded");
      const current = await getUserRoles(userId, accessToken);
      if (!current.includes(name)) return { skipped: true as const };
      await updateUserRoles(
        userId,
        current.filter((r) => r !== name),
        accessToken,
      );
      return { skipped: false as const };
    },
    onSuccess: (res) => {
      void queryClient.invalidateQueries({ queryKey: ["iam-role-members", roleId] });
      if (res.skipped) message.info("User was not in this role.");
      else message.success("Removed from role.");
    },
    onError: () => {
      message.error("Failed to remove member.");
    },
  });

  const membersTotalCount = roleMembers?.totalCount ?? 0;
  const membersItems: RoleMemberDto[] = roleMembers?.items ?? [];
  const membersTotalPages = Math.max(1, Math.ceil(membersTotalCount / membersPageSize));
  const canPrevMembers = membersPageIndex > 0;
  const canNextMembers = membersPageIndex + 1 < membersTotalPages;

  const memberColumns: ColumnsType<RoleMemberDto> = useMemo(
    () => [
      {
        title: "User",
        dataIndex: "userName",
        key: "user",
        render: (_value, record) => (
          <div className="min-w-0">
            <div className="font-medium">{record.userName ?? "-"}</div>
            <div className="text-xs text-muted-foreground">
              {[record.name, record.surname].filter(Boolean).join(" ") || "-"}
            </div>
          </div>
        ),
      },
      {
        title: "Email",
        dataIndex: "email",
        key: "email",
        render: (value) => <span className="mg-data">{value ?? "-"}</span>,
      },
      {
        title: "Status",
        dataIndex: "isActive",
        key: "status",
        width: 120,
        render: (value: boolean) => (
          <Tag color={value ? "green" : "default"}>{value ? "Active" : "Inactive"}</Tag>
        ),
      },
      {
        title: "",
        key: "actions",
        width: 100,
        align: "right",
        render: (_value, record) => (
          <Popconfirm
            title="Remove this user from the role?"
            okText="Remove"
            okButtonProps={{ danger: true }}
            onConfirm={() => removeMemberMutation.mutate(record.id)}
          >
            <Button type="link" danger size="small" disabled={removeMemberMutation.isPending}>
              Remove
            </Button>
          </Popconfirm>
        ),
      },
    ],
    [removeMemberMutation],
  );

  const handleTogglePermission = (groupName: string, permName: string) => {
    if (!draftPermissionGroups) return;
    setDraftPermissionGroups((prev) => {
      if (!prev) return prev;
      return prev.map((g) => {
        if (g.name !== groupName) return g;
        return {
          ...g,
          permissions: g.permissions.map((p) =>
            p.name === permName ? { ...p, isGranted: !p.isGranted } : p,
          ),
        };
      });
    });
  };

  const handleGrantAllInGroup = (groupName: string, isGranted: boolean) => {
    if (!draftPermissionGroups) return;
    setDraftPermissionGroups((prev) => {
      if (!prev) return prev;
      return prev.map((g) => {
        if (g.name !== groupName) return g;
        return {
          ...g,
          permissions: g.permissions.map((p) => ({ ...p, isGranted })),
        };
      });
    });
  };

  const handleCancelChanges = () => {
    if (!serverPermissionGroups) return;
    setDraftPermissionGroups(serverPermissionGroups);
    message.info("Changes discarded.");
  };

  const handleSaveChanges = async () => {
    if (!draftPermissionGroups) return;
    if (!isDirty) return;
    try {
      await permissionsMutation.mutateAsync(draftPermissionGroups);
      message.success("Permissions updated.");
    } catch {
      message.error("Failed to update permissions. Please try again.");
    }
  };

  const handleCopyRoleId = async () => {
    try {
      await navigator.clipboard.writeText(roleId);
      message.success("Role ID copied.");
    } catch {
      message.error("Could not copy Role ID.");
    }
  };

  const permissionSearchText = permissionSearch.trim().toLowerCase();
  const filteredDraftGroups = useMemo(() => {
    const groups = draftPermissionGroups ?? [];
    return groups
      .map((g) => {
        const perms = g.permissions.filter((p) => {
          const label = (p.displayName ?? p.name).toLowerCase();
          const matchSearch = !permissionSearchText || label.includes(permissionSearchText);
          const matchGranted = !showGrantedOnly || p.isGranted;
          const key = `${g.name}::${p.name}`;
          const matchChanged = !showChangedOnly || changedKeys.has(key);
          return matchSearch && matchGranted && matchChanged;
        });
        return { ...g, permissions: perms };
      })
      .filter((g) => g.permissions.length > 0);
  }, [
    changedKeys,
    draftPermissionGroups,
    permissionSearchText,
    showChangedOnly,
    showGrantedOnly,
  ]);

  const tabsItems: TabsProps["items"] = [
    { key: "permissions", label: "Permissions" },
    { key: "members", label: "Members" },
  ];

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

  return (
    <div className="space-y-4">
      <div className="sticky top-0 z-20 border-b border-white/10 bg-background/70 backdrop-blur supports-[backdrop-filter]:bg-background/50">
        <div className="px-6 py-4">
          <Flex align="center" justify="space-between" gap={16} wrap>
            <Space direction="vertical" size={4}>
              <Breadcrumb
                items={[
                  {
                    title: (
                      <button
                        type="button"
                        className="text-xs text-muted-foreground hover:underline"
                        onClick={() => router.push("/admin/iam/roles" as Route)}
                      >
                        Roles
                      </button>
                    ),
                  },
                  { title: "Role details" },
                ]}
              />
              <div className="flex flex-wrap items-center gap-3">
                <Typography.Title level={4} style={{ margin: 0 }}>
                  {role.name}
                </Typography.Title>
                {isDirty && <Tag color="gold">Unsaved changes</Tag>}
                <Space size={6}>
                  <Tag className="mg-data" color="blue">
                    {role.id}
                  </Tag>
                  <Button
                    size="small"
                    icon={<CopyOutlined />}
                    onClick={handleCopyRoleId}
                    aria-label="Copy role ID"
                  />
                </Space>
              </div>
            </Space>

            <Space>
              <Button onClick={() => router.push("/admin/iam/roles" as Route)}>Back</Button>
              <Button disabled={!isDirty || permissionsMutation.isPending} onClick={handleCancelChanges}>
                Cancel
              </Button>
              <Button
                type="primary"
                disabled={!isDirty}
                loading={permissionsMutation.isPending}
                onClick={handleSaveChanges}
              >
                Save
              </Button>
            </Space>
          </Flex>
        </div>
      </div>

      <div className="px-6">
        <Tabs activeKey={activeTab} items={tabsItems} onChange={(k) => setActiveTab(k as TabKey)} />
      </div>

      <div className="px-6 pb-8">
        {activeTab === "permissions" && (
          <div className="grid gap-4 lg:grid-cols-[340px_1fr]">
            <Card className="mg-card" styles={{ body: { padding: 20 } }}>
              <Space direction="vertical" size={12} style={{ width: "100%" }}>
                <Typography.Text type="secondary" className="text-xs font-semibold tracking-wide uppercase">
                  Permissions
                </Typography.Text>
                <Input
                  allowClear
                  placeholder="Search permissions…"
                  value={permissionSearch}
                  onChange={(e) => setPermissionSearch(e.target.value)}
                />
                <Divider className="mg-divider" />
                <Space direction="vertical" size={10}>
                  <Checkbox checked={showGrantedOnly} onChange={(e) => setShowGrantedOnly(e.target.checked)}>
                    Granted only
                  </Checkbox>
                  <Checkbox checked={showChangedOnly} onChange={(e) => setShowChangedOnly(e.target.checked)}>
                    Changed only
                  </Checkbox>
                </Space>
                <Divider className="mg-divider" />
                <Space direction="vertical" size={6}>
                  <Typography.Text type="secondary" className="text-xs">
                    Tip
                  </Typography.Text>
                  <Typography.Text type="secondary" className="text-xs">
                    Changes are staged until you press <b>Save</b>.
                  </Typography.Text>
                </Space>
              </Space>
            </Card>

            <div className="space-y-4">
              {isLoadingPermissions && (
                <Card className="mg-card" styles={{ body: { padding: 20 } }}>
                  <Skeleton active paragraph={{ rows: 6 }} />
                </Card>
              )}
              {isPermissionsError && (
                <Card className="mg-card" styles={{ body: { padding: 20 } }}>
                  <Typography.Text type="danger">Failed to load permissions.</Typography.Text>
                </Card>
              )}

              {!isLoadingPermissions && !isPermissionsError && (
                <Card className="mg-card" styles={{ body: { padding: 0 } }}>
                  <div className="px-5 pt-5 pb-3">
                    <Flex align="center" justify="space-between" gap={12} wrap>
                      <Space direction="vertical" size={2}>
                        <Typography.Text className="text-sm font-semibold">Permission groups</Typography.Text>
                        <Typography.Text type="secondary" className="text-xs">
                          Showing <b>{filteredDraftGroups.length}</b> groups
                        </Typography.Text>
                      </Space>
                      <Space>
                        <Button disabled={!isDirty || permissionsMutation.isPending} onClick={handleCancelChanges}>
                          Cancel
                        </Button>
                        <Button
                          type="primary"
                          disabled={!isDirty}
                          loading={permissionsMutation.isPending}
                          onClick={handleSaveChanges}
                        >
                          Save changes
                        </Button>
                      </Space>
                    </Flex>
                  </div>
                  <Divider className="mg-divider" />

                  <div className="px-2 pb-2">
                    {filteredDraftGroups.length === 0 ? (
                      <div className="px-4 py-8 text-center">
                        <Typography.Text type="secondary">No permissions match your filters.</Typography.Text>
                        <div className="mt-3">
                          <Space>
                            <Button
                              onClick={() => {
                                setPermissionSearch("");
                                setShowGrantedOnly(false);
                                setShowChangedOnly(false);
                              }}
                            >
                              Reset filters
                            </Button>
                          </Space>
                        </div>
                      </div>
                    ) : (
                    <Collapse
                      accordion={false}
                      bordered={false}
                      className="sf-antd-collapse"
                      items={filteredDraftGroups.map((group) => {
                        const meta = getGroupMeta(group.name);
                        const header = (
                          <Flex align="center" justify="space-between" gap={12} wrap>
                            <Space direction="vertical" size={0}>
                              <Typography.Text className="font-medium">
                                {group.displayName ?? group.name}
                              </Typography.Text>
                              <Space size={8} wrap>
                                <Tag className="mg-data" color="blue">
                                  {meta.grantedCount}/{meta.totalCount} granted
                                </Tag>
                                {meta.changedCount > 0 && (
                                  <Tag className="mg-data" color="gold">
                                    {meta.changedCount} changed
                                  </Tag>
                                )}
                              </Space>
                            </Space>
                            <Space>
                              <Button
                                size="small"
                                disabled={permissionsMutation.isPending}
                                onClick={(e) => {
                                  e.stopPropagation();
                                  handleGrantAllInGroup(group.name, true);
                                }}
                              >
                                Grant all
                              </Button>
                              <Button
                                size="small"
                                disabled={permissionsMutation.isPending}
                                onClick={(e) => {
                                  e.stopPropagation();
                                  handleGrantAllInGroup(group.name, false);
                                }}
                              >
                                Revoke all
                              </Button>
                            </Space>
                          </Flex>
                        );

                        return {
                          key: group.name,
                          label: header,
                          children: (
                            <div className="grid gap-3 py-2 md:grid-cols-2">
                              {group.permissions.map((perm) => {
                                const key = `${group.name}::${perm.name}`;
                                const isChanged = changedKeys.has(key);
                                return (
                                  <div
                                    key={perm.name}
                                    className="flex items-center justify-between gap-3 rounded-xl border border-white/10 bg-white/0 px-3 py-2"
                                  >
                                    <div className="min-w-0">
                                      <Typography.Text className="block truncate">
                                        {perm.displayName ?? perm.name}
                                      </Typography.Text>
                                      {isChanged && (
                                        <Typography.Text type="secondary" className="text-xs">
                                          Staged change
                                        </Typography.Text>
                                      )}
                                    </div>
                                    <Switch
                                      checked={perm.isGranted}
                                      disabled={permissionsMutation.isPending}
                                      aria-label={`Toggle permission ${perm.displayName ?? perm.name}`}
                                      onChange={() => handleTogglePermission(group.name, perm.name)}
                                    />
                                  </div>
                                );
                              })}
                            </div>
                          ),
                        };
                      })}
                    />
                    )}
                  </div>
                </Card>
              )}
            </div>
          </div>
        )}

        {activeTab === "members" && (
          <Card className="mg-card" styles={{ body: { padding: 20 } }}>
            <Space direction="vertical" size={14} style={{ width: "100%" }}>
              <Flex align="center" justify="space-between" gap={12} wrap>
                <Space direction="vertical" size={0}>
                  <Typography.Text className="text-sm font-semibold">Members</Typography.Text>
                  <Typography.Text type="secondary" className="text-xs">
                    Users assigned to this role
                  </Typography.Text>
                </Space>
                <Space wrap align="center">
                  <Button
                    type="primary"
                    onClick={() => {
                      setAddMemberOpen(true);
                      setAddMemberSearchInput("");
                      setAddMemberSearch("");
                    }}
                  >
                    Add member
                  </Button>
                  <Input
                    allowClear
                    placeholder="Search username/email/name…"
                    value={membersFilterInput}
                    onChange={(e) => setMembersFilterInput(e.target.value)}
                    style={{ maxWidth: 360 }}
                  />
                </Space>
              </Flex>

              <Divider className="mg-divider" />

              {isMembersError && <Typography.Text type="danger">Failed to load role members.</Typography.Text>}

              <div className="sf-antd-table">
                <Table<RoleMemberDto>
                  size="middle"
                  rowKey={(r) => r.id}
                  columns={memberColumns}
                  dataSource={membersItems}
                  loading={isLoadingMembers}
                  pagination={
                    membersTotalCount > 0
                      ? {
                          current: membersPageIndex + 1,
                          pageSize: membersPageSize,
                          total: membersTotalCount,
                          showSizeChanger: false,
                          onChange: (page) => setMembersPageIndex(Math.max(0, page - 1)),
                          showTotal: (total, range) => `${range[0]}-${range[1]} of ${total}`,
                        }
                      : false
                  }
                  locale={{
                    emptyText: isLoadingMembers ? " " : "No members found.",
                  }}
                />
              </div>

              {membersTotalCount > 0 && (
                <Flex align="center" justify="space-between" gap={12} wrap>
                  <Typography.Text type="secondary" className="text-xs">
                    Tip: use search to quickly find a user.
                  </Typography.Text>
                  <Space>
                    <Button
                      size="small"
                      disabled={!canPrevMembers}
                      onClick={() => setMembersPageIndex((p) => Math.max(0, p - 1))}
                    >
                      Prev
                    </Button>
                    <Typography.Text type="secondary" className="text-xs">
                      Page {membersPageIndex + 1} / {membersTotalPages}
                    </Typography.Text>
                    <Button
                      size="small"
                      disabled={!canNextMembers}
                      onClick={() => setMembersPageIndex((p) => p + 1)}
                    >
                      Next
                    </Button>
                  </Space>
                </Flex>
              )}
            </Space>
          </Card>
        )}
      </div>

      <Modal
        title={`Add member — ${role.name}`}
        open={addMemberOpen}
        onCancel={() => {
          setAddMemberOpen(false);
          setAddMemberSearchInput("");
          setAddMemberSearch("");
        }}
        footer={null}
        destroyOnClose
      >
        <Typography.Text type="secondary" className="text-xs block mb-3">
          Search by username, email, or name (at least 2 characters).
        </Typography.Text>
        <Input
          allowClear
          placeholder="Search users…"
          value={addMemberSearchInput}
          onChange={(e) => setAddMemberSearchInput(e.target.value)}
          className="mb-3"
        />
        {addMemberSearch.length > 0 && addMemberSearch.length < 2 && (
          <Typography.Text type="secondary" className="text-xs">
            Type at least 2 characters to search.
          </Typography.Text>
        )}
        <List
          className="mt-2 max-h-[min(360px,50vh)] overflow-y-auto"
          loading={addMemberUsersQuery.isFetching}
          dataSource={addMemberUsersQuery.data?.items ?? []}
          locale={{ emptyText: addMemberSearch.length >= 2 ? "No users found." : " " }}
          renderItem={(u) => (
            <List.Item
              actions={[
                <Button
                  key="add"
                  type="primary"
                  size="small"
                  loading={addMemberMutation.isPending}
                  onClick={() => addMemberMutation.mutate(u)}
                >
                  Add
                </Button>,
              ]}
            >
              <List.Item.Meta title={<span className="mg-data">{u.userName}</span>} description={u.email} />
            </List.Item>
          )}
        />
      </Modal>
    </div>
  );
}

