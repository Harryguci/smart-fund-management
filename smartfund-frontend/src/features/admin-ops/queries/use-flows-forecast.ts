"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getFlowsForecast, getLiquidityAlerts } from "@/lib/api/admin/ai";
import type {
  FlowsForecastResponse,
  LiquidityAlertResponse,
} from "@/lib/api/admin/types";

type FlowsForecastOptions = {
  fundId?: string;
  horizonDays: number;
};

export function useFlowsForecast(options: FlowsForecastOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<FlowsForecastResponse>({
    queryKey: ["admin", "ai", "flows-forecast", options],
    enabled: Boolean(accessToken && options.fundId),
    queryFn: () =>
      getFlowsForecast(options.fundId ?? "", options.horizonDays, accessToken ?? ""),
  });
}

type LiquidityAlertsOptions = {
  fundId?: string;
};

export function useLiquidityAlerts(options: LiquidityAlertsOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<LiquidityAlertResponse>({
    queryKey: ["admin", "ai", "liquidity-alerts", options],
    enabled: Boolean(accessToken && options.fundId),
    queryFn: () => getLiquidityAlerts(options.fundId ?? "", accessToken ?? ""),
  });
}

