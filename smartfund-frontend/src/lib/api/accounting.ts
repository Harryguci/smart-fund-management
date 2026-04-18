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
  const res = await fetch('/api/accounting/nav/calculate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  if (!res.ok) {
    const error = await res.text();
    throw new Error(`Failed to calculate NAV: ${error}`);
  }
  return res.json();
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

  const url = `/api/accounting/nav/results?${searchParams.toString()}`;
  const res = await fetch(url);
  if (!res.ok) {
    const error = await res.text();
    throw new Error(`Failed to fetch NAV results: ${error}`);
  }
  return res.json();
}

/**
 * Get detailed breakdown of a specific NAV calculation.
 */
export async function getNavCalculationDetails(id: string): Promise<NavCalculationDto> {
  const res = await fetch(`/api/accounting/nav/results/${id}/details`);
  if (!res.ok) {
    const error = await res.text();
    throw new Error(`Failed to fetch NAV calculation details: ${error}`);
  }
  return res.json();
}

/**
 * Fetch list of funds for dropdown selection.
 */
export async function getFunds(): Promise<FundListItemDto[]> {
  const res = await fetch('/api/accounting/nav/funds');
  if (!res.ok) {
    const error = await res.text();
    throw new Error(`Failed to fetch funds: ${error}`);
  }
  return res.json();
}
