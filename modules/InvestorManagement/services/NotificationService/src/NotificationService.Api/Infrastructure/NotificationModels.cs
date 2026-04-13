namespace NotificationService.Api.Infrastructure;

public static class NotificationRecipientType
{
    public const string User = "User";
    public const string Role = "Role";
}

public sealed record NotificationCreateModel
{
    public required string RecipientType { get; init; }
    public required string RecipientKey { get; init; }
    public required string Title { get; init; }
    public required string Body { get; init; }
    public required string Category { get; init; }
    public required string Severity { get; init; }
    public required string SourceEvent { get; init; }
    public required string SourceCorrelationId { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed record NotificationReadModel
{
    public Guid Id { get; init; }
    public string RecipientType { get; init; } = NotificationRecipientType.User;
    public string RecipientKey { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string Category { get; init; } = "General";
    public string Severity { get; init; } = "Info";
    public string SourceEvent { get; init; } = string.Empty;
    public string SourceCorrelationId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
}
