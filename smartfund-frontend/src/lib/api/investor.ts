import { apiRequest } from "@/lib/api/http";

import { InvestorDto, BankAccountDto, CreateBankAccountDto, UpdateInvestorDto, PagedResultDto } from "./investor-types";

export async function getInvestorProfile(
  userId: string,
  accessToken: string,
): Promise<InvestorDto> {
  return apiRequest<InvestorDto>(`/api/investors/by-user/${userId}`, {
    accessToken,
  });
}

export async function updateInvestorProfile(
  id: string,
  data: UpdateInvestorDto,
  accessToken: string,
): Promise<InvestorDto> {
  return apiRequest<InvestorDto>(`/api/investors/${id}`, {
    method: "PUT",
    body: JSON.stringify(data),
    accessToken,
  });
}

export async function getBankAccounts(
  investorId: string,
  accessToken: string,
): Promise<BankAccountDto[]> {
  const result = await apiRequest<PagedResultDto<BankAccountDto>>(`/api/investors/${investorId}/bank-accounts`, {
    accessToken,
  });
  // Adjust if the API actually returns an array directly instead of PagedResultDto for sub-resources
  return result.items || (result as unknown as BankAccountDto[]);
}

export async function addBankAccount(
  investorId: string,
  data: CreateBankAccountDto,
  accessToken: string,
): Promise<BankAccountDto> {
  return apiRequest<BankAccountDto>(`/api/investors/${investorId}/bank-accounts`, {
    method: "POST",
    body: JSON.stringify(data),
    accessToken,
  });
}

export async function setBankAccountDefault(
  investorId: string,
  bankAccountId: string,
  accessToken: string,
): Promise<void> {
  return apiRequest<void>(`/api/investors/${investorId}/bank-accounts/${bankAccountId}/set-default`, {
    method: "PATCH",
    accessToken,
  });
}

export async function deleteBankAccount(
  investorId: string,
  bankAccountId: string,
  accessToken: string,
): Promise<void> {
  return apiRequest<void>(`/api/investors/${investorId}/bank-accounts/${bankAccountId}`, {
    method: "DELETE",
    accessToken,
  });
}
