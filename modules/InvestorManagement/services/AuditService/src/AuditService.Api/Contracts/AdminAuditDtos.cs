using System.Text.Json.Serialization;

namespace AuditService.Api.Contracts;

public enum AuditEntityTypeDto
{
    Fund,
    Investor,
    Transaction,
    Compliance,
    System
}

public sealed record AuditEntryDto
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = default!;

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; }

    [JsonPropertyName("userId")]
    public string UserId { get; init; } = default!;

    [JsonPropertyName("userName")]
    public string? UserName { get; init; }

    [JsonPropertyName("action")]
    public string Action { get; init; } = default!;

    [JsonPropertyName("entityType")]
    public AuditEntityTypeDto EntityType { get; init; }

    [JsonPropertyName("entityId")]
    public string EntityId { get; init; } = default!;

    [JsonPropertyName("entityDisplay")]
    public string? EntityDisplay { get; init; }

    [JsonPropertyName("details")]
    public string? Details { get; init; }

    [JsonPropertyName("result")]
    public string? Result { get; init; }
}

public sealed record AuditStreamFiltersDto
{
    public DateTimeOffset? FromDate { get; init; }
    public DateTimeOffset? ToDate { get; init; }
    public string? Actor { get; init; }
    public string? UserId { get; init; }
    public string? Action { get; init; }
    public AuditEntityTypeDto? EntityType { get; init; }
    public string? EntityId { get; init; }
    public string? Result { get; init; }

    /// <summary>Optional page size (1–500). Default applied in repository when null.</summary>
    public int? Limit { get; init; }

    /// <summary>Optional row offset for paging. Default 0 when null.</summary>
    public int? Offset { get; init; }
}

public sealed record CreateAuditEntryRequestDto
{
    public string UserId { get; init; } = string.Empty;
    public string? UserName { get; init; }
    public string Action { get; init; } = string.Empty;
    public AuditEntityTypeDto EntityType { get; init; }
    public string EntityId { get; init; } = string.Empty;
    public string? EntityDisplay { get; init; }
    public string? Details { get; init; }
    public string? Result { get; init; }
    public DateTimeOffset? Timestamp { get; init; }
}

