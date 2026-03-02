import { apiRequest } from "@/lib/api/http";

export type InvestorProfile = {
  id: string;
  userId: string;
  fullName: string;
  email: string;
  status: string;
};

export async function getInvestorProfile(
  userId: string,
  accessToken: string,
): Promise<InvestorProfile> {
  return apiRequest<InvestorProfile>(`/api/investors/v1/profiles/by-user/${userId}`, {
    accessToken,
  });
}
