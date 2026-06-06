namespace EkycService.FaceLogin;

public class FaceLoginVerifyResultDto
{
    public string Assertion { get; set; } = string.Empty;
    public int ExpiresInSeconds { get; set; }
}
