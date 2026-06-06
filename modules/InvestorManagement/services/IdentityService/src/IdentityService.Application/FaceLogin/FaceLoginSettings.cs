namespace IdentityService.FaceLogin;

public class FaceLoginSettings
{
    public const string SectionName = "FaceLogin";

    public string AssertionSigningKey { get; set; } = string.Empty;
}
