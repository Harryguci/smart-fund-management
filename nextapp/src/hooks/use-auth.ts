import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { configService } from "@/services/config.service";

/**
 * Hook to get current user information
 */
export function useCurrentUser() {
  const { data: session, status } = useSession();

  const { data: currentUser, isLoading } = useQuery({
    queryKey: ["currentUser"],
    queryFn: () => configService.getCurrentUser(),
    enabled: status === "authenticated",
    staleTime: 5 * 60 * 1000, // 5 minutes
  });

  return {
    currentUser,
    isLoading: status === "loading" || isLoading,
    isAuthenticated: status === "authenticated" && currentUser?.isAuthenticated,
    session,
  };
}

/**
 * Hook to check if user has a specific permission
 */
export function usePermission(permissionName: string) {
  const { isAuthenticated } = useCurrentUser();

  const { data: hasPermission, isLoading } = useQuery({
    queryKey: ["permission", permissionName],
    queryFn: () => configService.hasPermission(permissionName),
    enabled: isAuthenticated,
    staleTime: 5 * 60 * 1000,
  });

  return {
    hasPermission: hasPermission ?? false,
    isLoading,
  };
}

/**
 * Hook to get application configuration
 */
export function useAppConfig() {
  const { data: config, isLoading, refetch } = useQuery({
    queryKey: ["appConfig"],
    queryFn: () => configService.getConfiguration(),
    staleTime: 10 * 60 * 1000, // 10 minutes
  });

  return {
    config,
    isLoading,
    refetch,
  };
}

/**
 * Hook to get localized strings
 */
export function useLocalization() {
  const { config } = useAppConfig();

  const localize = (key: string, defaultValue?: string): string => {
    if (!config) return defaultValue || key;

    const resourceName = config.localization.defaultResourceName;
    return (
      config.localization.values[resourceName]?.[key] || defaultValue || key
    );
  };

  return {
    localize,
    languages: config?.localization.languages,
    currentCulture: config?.localization.currentCulture,
  };
}

/**
 * Hook to check feature flags
 */
export function useFeature(featureName: string) {
  const { data: isEnabled, isLoading } = useQuery({
    queryKey: ["feature", featureName],
    queryFn: () => configService.isFeatureEnabled(featureName),
    staleTime: 10 * 60 * 1000,
  });

  return {
    isEnabled: isEnabled ?? false,
    isLoading,
  };
}

/**
 * Hook to get current tenant information
 */
export function useTenant() {
  const { data: tenant, isLoading } = useQuery({
    queryKey: ["currentTenant"],
    queryFn: () => configService.getCurrentTenant(),
    staleTime: 5 * 60 * 1000,
  });

  const { data: isMultiTenancyEnabled } = useQuery({
    queryKey: ["multiTenancyEnabled"],
    queryFn: () => configService.isMultiTenancyEnabled(),
    staleTime: 10 * 60 * 1000,
  });

  return {
    tenant,
    isMultiTenancyEnabled: isMultiTenancyEnabled ?? false,
    isLoading,
  };
}
