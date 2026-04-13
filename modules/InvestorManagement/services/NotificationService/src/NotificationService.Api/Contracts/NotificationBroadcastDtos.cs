using System.Text.Json.Serialization;

namespace NotificationService.Api.Contracts;

public sealed class NotificationBroadcastRequest
{
    /// <summary>all | roles | user</summary>
    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    [JsonPropertyName("roleNames")]
    public string[]? RoleNames { get; set; }

    [JsonPropertyName("userId")]
    public Guid? UserId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "Broadcast";

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "Info";
}

public sealed record NotificationBroadcastResponse(int RecipientsWritten);
