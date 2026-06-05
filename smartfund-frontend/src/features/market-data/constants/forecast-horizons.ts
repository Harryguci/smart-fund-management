export type ForecastHorizonTier = "short" | "medium" | "long";

export const HORIZON_DAYS_BY_TIER: Record<ForecastHorizonTier, number> = {
  short: 7,
  medium: 30,
  long: 90,
};

export const FORECAST_HORIZON_TIERS: ForecastHorizonTier[] = [
  "short",
  "medium",
  "long",
];

export function tierFromHorizonDays(days: number): ForecastHorizonTier | undefined {
  for (const [tier, horizon] of Object.entries(HORIZON_DAYS_BY_TIER)) {
    if (horizon === days) return tier as ForecastHorizonTier;
  }
  return undefined;
}
