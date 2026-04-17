import useSWR from "swr";
import { useSession } from "next-auth/react";
import { ApiError } from "./errors";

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

const fetcher = async (url: string, token?: string) => {
  const headers: HeadersInit = {
    "Content-Type": "application/json",
  };
  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }
  
  const res = await fetch(url, { headers });
  if (!res.ok) {
    const error = new ApiError(`API error: ${res.status}`);
    error.status = res.status;
    throw error;
  }
  return res.json();
};

export function useDashboardPreferences(options?: { enabled?: boolean }) {
  const { data: session } = useSession();
  const token = session?.accessToken as string | undefined;
  const enabled = options?.enabled ?? true;
  
  const { data, error, isLoading, mutate } = useSWR<DashboardPreferencesDto>(
    enabled && token ? [`/api/investors/v1/dashboard-preferences/me`, token] : null,
    ([url, t]) => fetcher(url, t)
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
  const res = await fetch(`/api/investors/v1/dashboard-preferences/me`, {
    method: "PUT",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify(update),
  });
  
  if (!res.ok) {
    const error = new ApiError(`API error: ${res.status}`);
    error.status = res.status;
    throw error;
  }
  
  return res.json();
}
