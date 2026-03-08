import { apiRequest } from "@/lib/api/http";

export type RegisterDto = {
  userName: string;
  emailAddress: string;
  password?: string;
  appName: string;
};

export async function registerUser(data: RegisterDto): Promise<any> {
  // Use public unauthenticated request for registration
  return apiRequest<any>("/api/account/register", {
    method: "POST",
    body: JSON.stringify(data),
  });
}
