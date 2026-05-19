namespace NotificationService.Api.Infrastructure;

public static class NotificationChannel
{
    public const string InApp = "inapp";
    public const string Email = "email";
    public const string Sms = "sms";
    public const string Push = "push";
}

public static class NotificationRecipientType
{
    public const string User = "User";
    public const string Role = "Role";
}

public static class NotificationDeliveryStatus
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Sent = "Sent";
    public const string Failed = "Failed";
    public const string RetryScheduled = "RetryScheduled";
    public const string DeadLettered = "DeadLettered";
}

public sealed record NotificationCreateModel
{
    public required string RecipientType { get; init; }
    public required string RecipientKey { get; init; }
    public required string Channel { get; init; } = NotificationChannel.InApp;
    public required string Title { get; init; }
    public required string Body { get; init; }
    public required string Category { get; init; }
    public required string Severity { get; init; }
    public required string SourceEvent { get; init; }
    public required string SourceCorrelationId { get; init; }
    public string? TemplateKey { get; init; }
    public string? VariablesJson { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed record NotificationReadModel
{
    public Guid Id { get; init; }
    public string RecipientType { get; init; } = NotificationRecipientType.User;
    public string RecipientKey { get; init; } = string.Empty;
    public string Channel { get; init; } = NotificationChannel.InApp;
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string Category { get; init; } = "General";
    public string Severity { get; init; } = "Info";
    public string SourceEvent { get; init; } = string.Empty;
    public string SourceCorrelationId { get; init; } = string.Empty;
    public string? VariablesJson { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
}

public sealed record PendingDeliveryModel
{
    public Guid DeliveryId { get; init; }
    public Guid NotificationId { get; init; }
    public string Channel { get; init; } = NotificationChannel.Email;
    public string RecipientType { get; init; } = NotificationRecipientType.User;
    public string RecipientKey { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public int AttemptCount { get; init; }
}
