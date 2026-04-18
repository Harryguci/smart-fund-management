import { apiRequest } from "@/lib/api/http";
import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";

export type ApplicationConfiguration = {
  auth: {
    grantedPolicies: Record<string, boolean>;
  };
};

export async function fetchApplicationConfiguration(accessToken?: string): Promise<ApplicationConfiguration> {
  return apiRequest<ApplicationConfiguration>("/api/abp/application-configuration", {
    accessToken,
  });
}

export function usePermissions() {
  const { data: session } = useSession();
  const accessToken = (session as { accessToken?: string } | null)?.accessToken;

  const { data: config, isLoading } = useQuery({
    queryKey: ["abp-application-configuration", accessToken],
    queryFn: () => fetchApplicationConfiguration(accessToken),
    enabled: !!accessToken,
    staleTime: 1000 * 60 * 5, // 5 minutes
  });

  const hasPermission = (permissionName: string): boolean => {
    return !!config && !!config.auth.grantedPolicies[permissionName];
  };

  return {
    hasPermission,
    isLoading,
    grantedPolicies: config?.auth.grantedPolicies ?? {},
  };
}
