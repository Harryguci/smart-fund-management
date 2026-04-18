import { apiRequest } from "@/lib/api/http";

// Accounting Service API types and client

export interface CalculateNavRequest {
  tradingDate: string; // ISO string
  fundId: string;
}

export interface NavCalculationDto {
  id: string;
  fundId: string;
  fundCode: string;
  calculationDate: string;
  status: string;
  totalAssets: number;
  totalLiabilities: number;
  outstandingShares: number;
  navPerShare: number;
  calculatedAt: string;
  detailsJson: string;
}

export interface FundListItemDto {
  id: string;
  code: string;
  name: string;
}

export interface PagedNavResults {
  totalCount: number;
  items: NavCalculationDto[];
}

/**
 * Trigger NAV calculation for a given fund and trading date.
 */
export async function calculateNav(request: CalculateNavRequest): Promise<NavCalculationDto> {
  return apiRequest<NavCalculationDto>("/api/accounting/nav/calculate", {
    method: "POST",
    body: JSON.stringify(request),
  });
}

/**
 * Fetch paginated NAV calculation results with optional filters.
 */
export async function getNavResults(params?: {
  fundId?: string;
  startDate?: string;
  endDate?: string;
  skipCount?: number;
  maxResultCount?: number;
}): Promise<PagedNavResults> {
  const searchParams = new URLSearchParams();
  if (params?.fundId) searchParams.append('fundId', params.fundId);
  if (params?.startDate) searchParams.append('startDate', params.startDate);
  if (params?.endDate) searchParams.append('endDate', params.endDate);
  if (params?.skipCount) searchParams.append('skipCount', params.skipCount.toString());
  if (params?.maxResultCount) searchParams.append('maxResultCount', params.maxResultCount.toString());

  const query = searchParams.toString();
  return apiRequest<PagedNavResults>(`/api/accounting/nav/results${query ? `?${query}` : ""}`);
}

/**
 * Get detailed breakdown of a specific NAV calculation.
 */
export async function getNavCalculationDetails(id: string): Promise<NavCalculationDto> {
  return apiRequest<NavCalculationDto>(`/api/accounting/nav/results/${id}/details`);
}

/**
 * Fetch list of funds for dropdown selection.
 */
export async function getFunds(): Promise<FundListItemDto[]> {
  return apiRequest<FundListItemDto[]>("/api/accounting/nav/funds");
}
