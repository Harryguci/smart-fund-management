namespace PaymentService.Api.Providers.PayOS;

public sealed class PayOsOptions
{
    public const string SectionName = "PaymentProviders:PayOS";

    public string ClientId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ChecksumKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api-merchant.payos.vn";
    public string ReturnUrl { get; set; } = "http://localhost:3000/deposit/return";
    public string CancelUrl { get; set; } = "http://localhost:3000/deposit/cancel";
    public string WebhookUrl { get; set; } = "http://localhost:5000/api/payments/webhook/PayOS";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(ChecksumKey);
}
