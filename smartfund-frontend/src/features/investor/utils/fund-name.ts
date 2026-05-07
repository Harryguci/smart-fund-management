import { PUBLIC_FUNDS } from "@/features/public/public-mock-data";

export function resolveFundName(fundId: string): string {
  return PUBLIC_FUNDS.find((f) => f.fundId === fundId)?.name ?? fundId;
}

export function resolveFundCode(fundId: string): string {
  return PUBLIC_FUNDS.find((f) => f.fundId === fundId)?.code ?? fundId.slice(0, 6).toUpperCase();
}
