namespace EkycService.Registration;

public enum RegistrationSessionStatusDto
{
    Draft = 0,
    DocumentReviewed = 1,
    FaceVerificationInProgress = 2,
    Verified = 3,
    Completed = 4,
    Failed = 5
}
