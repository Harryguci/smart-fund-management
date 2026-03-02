export class ApiError extends Error {
  constructor(
    message: string,
    public status: number,
    public code?: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export function mapApiError(status: number, code?: string): string {
  if (code === "InvestorProfileService:InvestorNotFound") {
    return "No investor profile exists for this account yet.";
  }
  if (status === 401) return "Your session has expired. Please sign in again.";
  if (status === 403) return "You do not have permission to access this resource.";
  if (status >= 500) return "The service is temporarily unavailable. Please try again.";
  return "The request failed. Please try again.";
}
