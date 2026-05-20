import { apiRequest } from "@/lib/api/http";

// Accounting Service API types and client

export interface CalculateNavRequest {
  tradingDate: string; // ISO string
  /** Accounting aggregate id when known */
  fundId?: string;
  /** Business fund id / code (fund_balance.fund_id); preferred when id is not a GUID */
  fundCode?: string;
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
export async function calculateNav(
  request: CalculateNavRequest,
  accessToken: string,
): Promise<NavCalculationDto> {
  return apiRequest<NavCalculationDto>("/api/accounting/nav/calculate", {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
  });
}

/**
 * Fetch paginated NAV calculation results with optional filters.
 */
export async function getNavResults(params?: {
  /** Accounting aggregate id (GUID) */
  fundId?: string;
  /** Business fund id / code (matches fund_balance.nav_calculation_runs.fund_id) */
  fundCode?: string;
  startDate?: string;
  endDate?: string;
  skipCount?: number;
  maxResultCount?: number;
}, accessToken?: string): Promise<PagedNavResults> {
  const searchParams = new URLSearchParams();
  if (params?.fundId) searchParams.append('fundId', params.fundId);
  if (params?.fundCode) searchParams.append('fundCode', params.fundCode);
  if (params?.startDate) searchParams.append('startDate', params.startDate);
  if (params?.endDate) searchParams.append('endDate', params.endDate);
  if (params?.skipCount) searchParams.append('skipCount', params.skipCount.toString());
  if (params?.maxResultCount) searchParams.append('maxResultCount', params.maxResultCount.toString());

  const query = searchParams.toString();
  const raw = await apiRequest<{
    totalCount?: number;
    TotalCount?: number;
    items?: NavCalculationDto[];
    Items?: NavCalculationDto[];
  }>(`/api/accounting/nav/results${query ? `?${query}` : ""}`, {
    accessToken,
  });
  return {
    totalCount: raw.totalCount ?? raw.TotalCount ?? 0,
    items: raw.items ?? raw.Items ?? [],
  };
}

/**
 * Fetch list of funds for dropdown selection.
 */
export async function getFunds(accessToken?: string): Promise<FundListItemDto[]> {
  return apiRequest<FundListItemDto[]>("/api/accounting/nav/funds", {
    accessToken,
  });
}

// --- Liabilities (debt payable) ---

export interface LiabilityDto {
  id: string;
  fundId: string;
  fundCode: string;
  liabilityType: string;
  liabilityTypeDisplay: string;
  amount: number;
  currency: string;
  accruedDate: string;
  dueDate?: string | null;
  status: string;
  notes?: string | null;
}

export interface LiabilityTypeCatalogItem {
  code: string;
  displayName: string;
}

export interface CreateLiabilityRequest {
  fundCode: string;
  liabilityType: string;
  amount: number;
  currency?: string;
  accruedDate: string;
  dueDate?: string;
  status?: string;
}

export interface NavCalculationDetailsDto {
  calculation: NavCalculationDto;
  holdings: Array<{
    securitySymbol: string;
    securityType: string;
    quantity: number;
    unitPrice?: number | null;
    marketValue: number;
  }>;
  liabilities: Array<{
    id: string;
    liabilityType: string;
    displayName: string;
    amount: number;
    currency: string;
    accruedDate: string;
    status: string;
    basis?: string | null;
  }>;
}

export async function getLiabilityTypes(
  accessToken?: string,
): Promise<LiabilityTypeCatalogItem[]> {
  return apiRequest<LiabilityTypeCatalogItem[]>(
    "/api/accounting/liabilities/types",
    { accessToken },
  );
}

export async function getLiabilities(
  params: {
    fundCode?: string;
    unpaidOnly?: boolean;
    maxResultCount?: number;
  },
  accessToken?: string,
): Promise<{ totalCount: number; items: LiabilityDto[] }> {
  const searchParams = new URLSearchParams();
  if (params.fundCode) searchParams.append("fundCode", params.fundCode);
  if (params.unpaidOnly) searchParams.append("unpaidOnly", "true");
  if (params.maxResultCount)
    searchParams.append("maxResultCount", String(params.maxResultCount));
  const query = searchParams.toString();
  const raw = await apiRequest<{
    totalCount?: number;
    items?: LiabilityDto[];
    Items?: LiabilityDto[];
    TotalCount?: number;
  }>(`/api/accounting/liabilities${query ? `?${query}` : ""}`, { accessToken });
  return {
    totalCount: raw.totalCount ?? raw.TotalCount ?? 0,
    items: raw.items ?? raw.Items ?? [],
  };
}

export async function createLiability(
  request: CreateLiabilityRequest,
  accessToken: string,
): Promise<LiabilityDto> {
  return apiRequest<LiabilityDto>("/api/accounting/liabilities", {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
  });
}

export async function markLiabilityPaid(
  id: string,
  accessToken: string,
): Promise<LiabilityDto> {
  return apiRequest<LiabilityDto>(`/api/accounting/liabilities/${id}/mark-paid`, {
    accessToken,
    method: "POST",
  });
}

export async function getNavCalculationDetails(
  id: string,
  accessToken?: string,
): Promise<NavCalculationDetailsDto> {
  return apiRequest<NavCalculationDetailsDto>(
    `/api/accounting/nav/results/${id}/details`,
    { accessToken },
  );
}
