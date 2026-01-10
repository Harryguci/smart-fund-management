import { httpClient } from "@/lib/http-client";
import {
  TenantDto,
  PagedResultDto,
  CreateTenantDto,
  UpdateTenantDto,
} from "@/types/abp";

/**
 * Tenant Service
 * Handles multi-tenant management operations
 */
class TenantService {
  /**
   * Get list of tenants
   */
  async getTenants(params?: {
    filter?: string;
    skipCount?: number;
    maxResultCount?: number;
  }): Promise<PagedResultDto<TenantDto>> {
    return httpClient.get("/api/multi-tenancy/tenants", { params });
  }

  /**
   * Get tenant by ID
   */
  async getTenant(id: string): Promise<TenantDto> {
    return httpClient.get(`/api/multi-tenancy/tenants/${id}`);
  }

  /**
   * Create new tenant
   */
  async createTenant(input: CreateTenantDto): Promise<TenantDto> {
    return httpClient.post("/api/multi-tenancy/tenants", input);
  }

  /**
   * Update existing tenant
   */
  async updateTenant(id: string, input: UpdateTenantDto): Promise<TenantDto> {
    return httpClient.put(`/api/multi-tenancy/tenants/${id}`, input);
  }

  /**
   * Delete tenant
   */
  async deleteTenant(id: string): Promise<void> {
    return httpClient.delete(`/api/multi-tenancy/tenants/${id}`);
  }
}

export const tenantService = new TenantService();
export default tenantService;
