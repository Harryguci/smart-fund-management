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
  if (code === "InvestorProfileService:EmailAlreadyExists") {
    return "This email is already linked to another investor profile. Sign in with that account, or use a different email if you are setting up a new investor.";
  }
  if (code === "InvestorProfileService:IdentityNumberAlreadyExists") {
    return "This identity number is already registered to another profile.";
  }
  if (code === "InvestorProfileService:UserAlreadyHasProfile") {
    return "A profile already exists for your account. Refresh the page to load it.";
  }
  if (code === "IdentityService:RegistrationNotConfigured") {
    return "Registration is not configured on the server. Contact support.";
  }
  if (code === "IdentityService:InvestorRegistrationFailed" || code === "IdentityService:SpecialistRegistrationFailed") {
    return "We could not create the account. Check username, email, and password requirements.";
  }
  if (code === "IdentityService:InvestorProfileCreationFailed") {
    return "Account was not completed because investor profile creation failed. Try again or contact support.";
  }
  if (code === "IdentityService:IdentityDocumentUploadFailed") {
    return "Your identity document could not be uploaded. Try a smaller file or a different format.";
  }
  if (status === 401) return "Your session has expired. Please sign in again.";
  if (status === 403) return "You do not have permission to access this resource.";
  if (status === 409 || status === 422)
    return "This request could not be completed because it conflicts with existing data. Check the details you entered.";
  if (status >= 500) return "The service is temporarily unavailable. Please try again.";
  return "The request failed. Please try again.";
}
