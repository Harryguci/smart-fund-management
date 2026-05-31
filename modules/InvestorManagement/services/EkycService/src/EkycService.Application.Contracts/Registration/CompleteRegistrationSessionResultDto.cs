namespace EkycService.Registration;

public class CompleteRegistrationSessionResultDto
{
    public string CompletionToken { get; set; } = string.Empty;
    public RegistrationSessionDto Session { get; set; } = new();
}
