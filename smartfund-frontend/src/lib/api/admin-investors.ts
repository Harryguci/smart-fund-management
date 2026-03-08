import { apiRequest } from "@/lib/api/http";
import { InvestorDto, PagedResultDto } from "./investor-types";

export async function getInvestors(
  params: {
    skipCount?: number;
    maxResultCount?: number;
    sorting?: string;
  },
  accessToken: string,
): Promise<PagedResultDto<InvestorDto>> {
  const query = new URLSearchParams();
  if (params.skipCount !== undefined) query.append("SkipCount", params.skipCount.toString());
  if (params.maxResultCount !== undefined) query.append("MaxResultCount", params.maxResultCount.toString());
  if (params.sorting) query.append("Sorting", params.sorting);

  return apiRequest<PagedResultDto<InvestorDto>>(`/api/investors/v1/profiles?${query.toString()}`, {
    accessToken,
  });
}

export async function getInvestorById(
  id: string,
  accessToken: string,
): Promise<InvestorDto> {
  return apiRequest<InvestorDto>(`/api/investors/v1/profiles/${id}`, {
    accessToken,
  });
}

export async function setInvestorStatus(
  id: string,
  action: "activate" | "suspend" | "deactivate",
  accessToken: string,
): Promise<void> {
  return apiRequest<void>(`/api/investors/v1/profiles/${id}/${action}`, {
    method: "PATCH",
    accessToken,
  });
}
