import { httpClient } from "@/lib/http-client";
import {
  IdentityUserDto,
  IdentityRoleDto,
  PagedResultDto,
  CreateIdentityUserDto,
  UpdateIdentityUserDto,
} from "@/types/abp";

/**
 * Identity Service
 * Handles user and role management operations
 */
class IdentityService {
  /**
   * Get list of users
   */
  async getUsers(params?: {
    filter?: string;
    skipCount?: number;
    maxResultCount?: number;
  }): Promise<PagedResultDto<IdentityUserDto>> {
    return httpClient.get("/api/identity/users", { params });
  }

  /**
   * Get user by ID
   */
  async getUser(id: string): Promise<IdentityUserDto> {
    return httpClient.get(`/api/identity/users/${id}`);
  }

  /**
   * Create new user
   */
  async createUser(input: CreateIdentityUserDto): Promise<IdentityUserDto> {
    return httpClient.post("/api/identity/users", input);
  }

  /**
   * Update existing user
   */
  async updateUser(
    id: string,
    input: UpdateIdentityUserDto
  ): Promise<IdentityUserDto> {
    return httpClient.put(`/api/identity/users/${id}`, input);
  }

  /**
   * Delete user
   */
  async deleteUser(id: string): Promise<void> {
    return httpClient.delete(`/api/identity/users/${id}`);
  }

  /**
   * Get list of roles
   */
  async getRoles(params?: {
    filter?: string;
    skipCount?: number;
    maxResultCount?: number;
  }): Promise<PagedResultDto<IdentityRoleDto>> {
    return httpClient.get("/api/identity/roles", { params });
  }

  /**
   * Get all assignable roles
   */
  async getAssignableRoles(): Promise<IdentityRoleDto[]> {
    const result = await httpClient.get<PagedResultDto<IdentityRoleDto>>(
      "/api/identity/roles/all"
    );
    return result.items;
  }

  /**
   * Get user roles
   */
  async getUserRoles(id: string): Promise<IdentityRoleDto[]> {
    const result = await httpClient.get<{ items: IdentityRoleDto[] }>(
      `/api/identity/users/${id}/roles`
    );
    return result.items;
  }
}

export const identityService = new IdentityService();
export default identityService;
