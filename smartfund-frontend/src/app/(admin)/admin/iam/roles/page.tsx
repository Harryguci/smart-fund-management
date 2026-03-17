"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getRoles, type RoleDto } from "@/lib/identity/iam-api";
import { Table } from "antd";
import type { ColumnsType } from "antd/es/table";

export default function RolesPage() {
  const router = useRouter();
  const [selectedRole, setSelectedRole] = useState<RoleDto | null>(null);
  const { data: session } = useSession();
  const accessToken = (session as { accessToken?: string } | null)?.accessToken;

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

  const columns: ColumnsType<RoleDto> = [
    {
      title: "Name",
      dataIndex: "name",
      key: "name",
    },
    {
      title: "Default",
      dataIndex: "isDefault",
      key: "isDefault",
      render: (value: boolean) => (value ? "Yes" : "No"),
    },
    {
      title: "Public",
      dataIndex: "isPublic",
      key: "isPublic",
      render: (value: boolean) => (value ? "Yes" : "No"),
    },
  ];

  return (
    <div className="p-6 space-y-4">
      <div className="flex items-center justify-between border-black">
        <div>
          <h1 className="text-xl font-semibold">Roles &amp; Permissions</h1>
          <p className="text-sm text-muted-foreground">
            Manage SmartFund roles and their permissions.
          </p>
        </div>
      </div>

      <div className="border rounded-xl bg-card overflow-hidden border-black">
        <Table<RoleDto>
          columns={columns}
          dataSource={data.items}
          rowKey="id"
          pagination={false}
          size="middle"
          className="sf-antd-table"
          onRow={(role) => ({
            onClick: () => setSelectedRole(role),
          })}
          rowClassName={() => "cursor-pointer"}
        />
      </div>
    </div>
  );
}

