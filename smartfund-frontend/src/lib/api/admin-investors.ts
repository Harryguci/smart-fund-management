import { apiRequest } from "@/lib/api/http";
import { InvestorDto, PagedResultDto } from "./investor-types";

export type AdminCreateInvestorDto = {
  userId: string;
  fullName: string;
  dateOfBirth: string;
  identityNumber: string;
  email: string;
  phone: string;
  address: {
    street?: string;
    city?: string;
    province?: string;
    postalCode?: string;
    country?: string;
  };
};

export type AdminUpdateInvestorDto = {
  fullName: string;
  dateOfBirth: string;
  email: string;
  phone: string;
  address: {
    street?: string;
    city?: string;
    province?: string;
    postalCode?: string;
    country?: string;
  };
};

export async function getInvestors(
  params: {
    filter?: string;
    skipCount?: number;
    maxResultCount?: number;
    sorting?: string;
  },
  accessToken: string,
): Promise<PagedResultDto<InvestorDto>> {
  const query = new URLSearchParams();
  if (params.filter) query.append("Filter", params.filter);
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

export async function createInvestorProfileAdmin(
  data: AdminCreateInvestorDto,
  accessToken: string,
): Promise<InvestorDto> {
  return apiRequest<InvestorDto>(`/api/investors/v1/profiles`, {
    method: "POST",
    body: JSON.stringify(data),
    accessToken,
  });
}

export async function updateInvestorProfileAdmin(
  id: string,
  data: AdminUpdateInvestorDto,
  accessToken: string,
): Promise<InvestorDto> {
  return apiRequest<InvestorDto>(`/api/investors/v1/profiles/${id}`, {
    method: "PUT",
    body: JSON.stringify(data),
    accessToken,
  });
}

export async function linkInvestorUserAdmin(
  id: string,
  userId: string,
  accessToken: string,
): Promise<InvestorDto> {
  return apiRequest<InvestorDto>(`/api/investors/v1/profiles/${id}/link-user`, {
    method: "PATCH",
    body: JSON.stringify({ userId }),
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
