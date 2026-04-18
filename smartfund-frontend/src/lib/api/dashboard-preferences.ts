import useSWR from "swr";
import { useSession } from "next-auth/react";
import { ApiError } from "./errors";
import { apiRequest } from "./http";

export interface DashboardPreferencesDto {
  id: string;
  investorId: string;
  watchlistSymbols: string;
  widgetLayout: string;
  selectedBenchmarks: string;
  refreshMode: string;
  defaultSymbols: string;
}

export interface UpdateDashboardPreferencesDto {
  watchlistSymbols?: string;
  widgetLayout?: string;
  selectedBenchmarks?: string;
  refreshMode?: string;
}

const fetcher = async (path: string, token?: string) => {
  return apiRequest<DashboardPreferencesDto>(path, {
    accessToken: token,
    method: "GET",
  });
};

export function useDashboardPreferences(options?: { enabled?: boolean }) {
  const { data: session } = useSession();
  const token = session?.accessToken as string | undefined;
  const enabled = options?.enabled ?? true;
  
  const key: [string, string] | null =
    enabled && token ? ["/api/investors/v1/dashboard-preferences/me", token] : null;

  const { data, error, isLoading, mutate } = useSWR<DashboardPreferencesDto, ApiError>(
    key,
    ([url, t]: [string, string]) => fetcher(url, t),
  );
  
  return {
    data,
    error,
    isLoading,
    mutate,
  };
}

export async function updateDashboardPreferences(
  update: UpdateDashboardPreferencesDto,
  token: string
): Promise<DashboardPreferencesDto> {
  return apiRequest<DashboardPreferencesDto>("/api/investors/v1/dashboard-preferences/me", {
    accessToken: token,
    method: "PUT",
    body: JSON.stringify(update),
  });
}
