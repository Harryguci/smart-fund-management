namespace EkycService.FaceLogin;

public class FaceLoginSettings
{
    public const string SectionName = "FaceLogin";

    public string AssertionSigningKey { get; set; } = string.Empty;

    public int AssertionLifetimeSeconds { get; set; } = 60;

    public int MaxAttemptsPerUserName { get; set; } = 10;

    public int AttemptWindowMinutes { get; set; } = 15;
}
