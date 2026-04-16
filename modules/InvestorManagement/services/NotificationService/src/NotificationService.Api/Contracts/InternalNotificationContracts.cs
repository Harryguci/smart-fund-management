using System.Text.Json.Serialization;
using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Contracts;

public sealed record SendNotificationCommand
{
    [JsonPropertyName("recipientType")]
    public string RecipientType { get; init; } = NotificationRecipientType.User;

    [JsonPropertyName("recipientKey")]
    public string RecipientKey { get; init; } = string.Empty;

    [JsonPropertyName("channels")]
    public string[] Channels { get; init; } = [NotificationChannel.InApp];

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("body")]
    public string Body { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = "General";

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = "info";

    [JsonPropertyName("sourceEvent")]
    public string SourceEvent { get; init; } = "internal.api";

    [JsonPropertyName("sourceCorrelationId")]
    public string SourceCorrelationId { get; init; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("templateKey")]
    public string? TemplateKey { get; init; }

    [JsonPropertyName("variables")]
    public Dictionary<string, string>? Variables { get; init; }
}

public sealed record SendOtpDeliveryCommand
{
    [JsonPropertyName("recipientType")]
    public string RecipientType { get; init; } = NotificationRecipientType.User;

    [JsonPropertyName("recipientKey")]
    public string RecipientKey { get; init; } = string.Empty;

    [JsonPropertyName("channel")]
    public string Channel { get; init; } = NotificationChannel.Sms;

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("otpReference")]
    public string OtpReference { get; init; } = string.Empty;

    [JsonPropertyName("maskedDestination")]
    public string MaskedDestination { get; init; } = string.Empty;

    [JsonPropertyName("correlationId")]
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString("N");
}

public sealed record SendNotificationResponse(
    Guid NotificationId,
    int DeliveriesCreated
);
