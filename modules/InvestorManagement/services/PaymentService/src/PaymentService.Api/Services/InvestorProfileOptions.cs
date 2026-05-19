namespace PaymentService.Api.Services;

public sealed class InvestorProfileOptions
{
    public const string SectionName = "InvestorProfile";

    public string BaseUrl { get; set; } = string.Empty;

    public string InternalApiKey { get; set; } = string.Empty;
}
