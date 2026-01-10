import { httpClient } from "@/lib/http-client";
import { ApplicationConfiguration } from "@/types/abp";

/**
 * Configuration Service
 * Handles fetching and caching of ABP application configuration
 */
class ConfigService {
  private config: ApplicationConfiguration | null = null;

  /**
   * Get application configuration from ABP backend
   */
  async getConfiguration(): Promise<ApplicationConfiguration> {
    if (this.config) {
      return this.config;
    }

    try {
      const config = await httpClient.get<ApplicationConfiguration>(
        "/api/abp/application-configuration"
      );
      this.config = config;
      return config;
    } catch (error) {
      console.error("Failed to fetch application configuration:", error);
      throw error;
    }
  }

  /**
   * Refresh application configuration
   */
  async refreshConfiguration(): Promise<ApplicationConfiguration> {
    this.config = null;
    return this.getConfiguration();
  }

  /**
   * Get localized string
   */
  async localize(key: string, defaultValue?: string): Promise<string> {
    const config = await this.getConfiguration();
    const resourceName = config.localization.defaultResourceName;
    const value =
      config.localization.values[resourceName]?.[key] || defaultValue || key;
    return value;
  }

  /**
   * Check if user has permission
   */
  async hasPermission(permissionName: string): Promise<boolean> {
    const config = await this.getConfiguration();
    return config.auth.grantedPolicies[permissionName] === true;
  }

  /**
   * Get current user
   */
  async getCurrentUser() {
    const config = await this.getConfiguration();
    return config.currentUser;
  }

  /**
   * Get setting value
   */
  async getSetting(key: string, defaultValue?: string): Promise<string> {
    const config = await this.getConfiguration();
    return config.setting.values[key] || defaultValue || "";
  }

  /**
   * Check if feature is enabled
   */
  async isFeatureEnabled(featureName: string): Promise<boolean> {
    const config = await this.getConfiguration();
    const value = config.features.values[featureName];
    return value === "true" || value === "True";
  }

  /**
   * Get current tenant
   */
  async getCurrentTenant() {
    const config = await this.getConfiguration();
    return config.currentTenant;
  }

  /**
   * Check if multi-tenancy is enabled
   */
  async isMultiTenancyEnabled(): Promise<boolean> {
    const config = await this.getConfiguration();
    return config.multiTenancy.isEnabled;
  }
}

export const configService = new ConfigService();
export default configService;
