import { apiRequest } from "@/lib/api/http";

export type RoleDto = {
  id: string;
  name: string;
  isDefault?: boolean;
  isPublic?: boolean;
};

export type PermissionGrantInfo = {
  name: string;
  displayName?: string;
  parentName?: string;
  isGranted: boolean;
};

export type PermissionGroupResult = {
  name: string;
  displayName?: string;
  permissions: PermissionGrantInfo[];
};

export type GetRolesResponse = {
  items: RoleDto[];
  totalCount: number;
};

export async function getRoles(accessToken?: string): Promise<GetRolesResponse> {
  return apiRequest<GetRolesResponse>("/api/identity/roles", {
    accessToken,
  });
}

export async function getRole(roleId: string, accessToken?: string): Promise<RoleDto> {
  return apiRequest<RoleDto>(`/api/identity/roles/${roleId}`, {
    accessToken,
  });
}

export type PermissionGroupResponse = {
  groups: PermissionGroupResult[];
};

export async function getRolePermissions(roleId: string, accessToken?: string): Promise<PermissionGroupResponse> {
  const providerKey = encodeURIComponent(roleId);
  return apiRequest<PermissionGroupResponse>(`/api/permission-management/permissions?providerName=R&providerKey=${providerKey}`, {
    accessToken,
  });
}

export type UpdateRolePermissionsRequest = {
  permissions: { name: string; isGranted: boolean }[];
};

export async function updateRolePermissions(roleId: string, body: UpdateRolePermissionsRequest, accessToken?: string): Promise<void> {
  const providerKey = encodeURIComponent(roleId);
  await apiRequest<unknown>(`/api/permission-management/permissions?providerName=R&providerKey=${providerKey}`, {
    accessToken,
    method: "PUT",
    body: JSON.stringify(body),
  });
}

export type UserSummaryDto = {
  id: string;
  userName: string;
  email: string;
};

export type GetUsersResponse = {
  items: UserSummaryDto[];
  totalCount: number;
};

export type PagedResultDto<T> = {
  items: T[];
  totalCount: number;
};

export type RoleMemberDto = {
  id: string;
  userName?: string;
  email?: string;
  name?: string;
  surname?: string;
  isActive: boolean;
};

export type GetRoleMembersInput = {
  skipCount: number;
  maxResultCount: number;
  filter?: string;
  sorting?: string;
};

export async function getRoleMembers(
  roleId: string,
  input: GetRoleMembersInput,
  accessToken?: string,
): Promise<PagedResultDto<RoleMemberDto>> {
  const params = new URLSearchParams();
  params.set("skipCount", String(input.skipCount));
  params.set("maxResultCount", String(input.maxResultCount));
  if (input.filter) params.set("filter", input.filter);
  if (input.sorting) params.set("sorting", input.sorting);

  return apiRequest<PagedResultDto<RoleMemberDto>>(
    `/api/identity/roles/${encodeURIComponent(roleId)}/users?${params.toString()}`,
    {
      accessToken,
    },
  );
}

export async function searchUsers(filter: string, accessToken?: string): Promise<GetUsersResponse> {
  const params = new URLSearchParams();
  if (filter) params.set("filter", filter);
  params.set("maxResultCount", "20");

  return apiRequest<GetUsersResponse>(`/api/identity/users?${params.toString()}`, {
    accessToken,
  });
}

export async function getIdentityUser(userId: string, accessToken?: string): Promise<IdentityUserDto | null> {
  try {
    return await apiRequest<IdentityUserDto>(`/api/identity/users/${encodeURIComponent(userId)}`, {
      accessToken,
    });
  } catch (error: any) {
    if (error?.status === 404) return null;
    throw error;
  }
}

export async function getUserRoles(userId: string, accessToken?: string): Promise<string[]> {
  const response = await apiRequest<{ items: { name: string }[] }>(`/api/identity/users/${userId}/roles`, {
    accessToken,
  });
  return response.items.map((r) => r.name);
}

export async function updateUserRoles(userId: string, roles: string[], accessToken?: string): Promise<void> {
  await apiRequest<unknown>(`/api/identity/users/${userId}/roles`, {
    accessToken,
    method: "PUT",
    body: JSON.stringify({ roleNames: roles }),
  });
}

export type CreateIdentityUserInput = {
  userName: string;
  name?: string;
  surname?: string;
  email: string;
  phoneNumber?: string;
  isActive?: boolean;
  lockoutEnabled?: boolean;
  password: string;
  shouldChangePasswordOnNextLogin?: boolean;
};

export type IdentityUserDto = {
  id: string;
  userName: string;
  name?: string;
  surname?: string;
  email: string;
  phoneNumber?: string;
  isActive: boolean;
};

export async function createIdentityUser(
  input: CreateIdentityUserInput,
  accessToken?: string,
): Promise<IdentityUserDto> {
  return apiRequest<IdentityUserDto>("/api/identity/users", {
    accessToken,
    method: "POST",
    body: JSON.stringify(input),
  });
}

