import { apiRequest } from "@/lib/api/http";

export type SpecialistRegistrationRequestDto = {
  id: string;
  userId: string;
  userName?: string;
  email?: string;
  department: string;
  reason: string;
  status: string;
  creationTime: string;
};

export async function listPendingSpecialistRegistrations(
  accessToken: string,
): Promise<SpecialistRegistrationRequestDto[]> {
  return apiRequest<SpecialistRegistrationRequestDto[]>(
    "/api/identity/admin/specialist-registrations/pending",
    { accessToken },
  );
}

export async function approveSpecialistRegistration(id: string, accessToken: string): Promise<void> {
  await apiRequest<unknown>(`/api/identity/admin/specialist-registrations/${id}/approve`, {
    method: "POST",
    accessToken,
  });
}

export async function rejectSpecialistRegistration(id: string, accessToken: string): Promise<void> {
  await apiRequest<unknown>(`/api/identity/admin/specialist-registrations/${id}/reject`, {
    method: "POST",
    accessToken,
  });
}
