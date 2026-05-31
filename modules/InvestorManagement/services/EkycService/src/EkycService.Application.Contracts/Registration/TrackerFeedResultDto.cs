namespace EkycService.Registration;

public class TrackerFeedResultDto
{
    public bool Matched { get; set; }
    public float SimilarityScore { get; set; }
    public string Direction { get; set; } = string.Empty;
    public RegistrationSessionDto Session { get; set; } = new();
    public string? Message { get; set; }
}
