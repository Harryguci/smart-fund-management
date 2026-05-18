using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Contracts;

public sealed record CreateManagedReportRequestDto
{
    [JsonPropertyName("reportType")]
    public string ReportType { get; init; } = default!;

    [JsonPropertyName("title")]
    public string Title { get; init; } = default!;

    [JsonPropertyName("summary")]
    public string? Summary { get; init; }

    [JsonPropertyName("attachments")]
    public IReadOnlyList<CreateManagedReportAttachmentDto> Attachments { get; init; } = [];
}

public sealed record CreateManagedReportAttachmentDto
{
    [JsonPropertyName("fileName")]
    public string FileName { get; init; } = default!;

    [JsonPropertyName("contentType")]
    public string ContentType { get; init; } = default!;

    [JsonPropertyName("fileBytes")]
    public byte[] FileBytes { get; init; } = [];
}

public sealed class ManagedReportAttachmentDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }

    [JsonPropertyName("fileName")]
    public string FileName { get; init; } = default!;

    [JsonPropertyName("contentType")]
    public string ContentType { get; init; } = default!;

    [JsonPropertyName("extension")]
    public string Extension { get; init; } = default!;

    [JsonPropertyName("fileSize")]
    public long FileSize { get; init; }

    [JsonPropertyName("canPreview")]
    public bool CanPreview { get; init; }

    [JsonPropertyName("previewKind")]
    public string? PreviewKind { get; init; }

    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }
}

public class ManagedReportSummaryDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }

    [JsonPropertyName("reportType")]
    public string ReportType { get; init; } = default!;

    [JsonPropertyName("title")]
    public string Title { get; init; } = default!;

    [JsonPropertyName("summary")]
    public string? Summary { get; init; }

    [JsonPropertyName("createdBy")]
    public Guid CreatedBy { get; init; }

    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "Draft";

    [JsonPropertyName("publishedAtUtc")]
    public DateTime? PublishedAtUtc { get; init; }

    [JsonPropertyName("publishedBy")]
    public Guid? PublishedBy { get; init; }

    [JsonPropertyName("attachmentCount")]
    public int AttachmentCount { get; init; }

    [JsonPropertyName("previewableAttachmentCount")]
    public int PreviewableAttachmentCount { get; init; }
}

public sealed class ManagedReportDetailDto : ManagedReportSummaryDto
{
    [JsonPropertyName("attachments")]
    public IReadOnlyList<ManagedReportAttachmentDto> Attachments { get; init; } = [];
}

public sealed class ManagedReportAttachmentContentDto
{
    public string FileName { get; init; } = default!;

    public string ContentType { get; init; } = "application/octet-stream";

    public byte[] FileBytes { get; init; } = [];

    public bool CanPreview { get; init; }
}

public sealed record ManagedReportsListResponseDto
{
    [JsonPropertyName("items")]
    public IReadOnlyList<ManagedReportSummaryDto> Items { get; init; } = [];

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; }
}
