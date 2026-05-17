using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Contracts;

public sealed record CreateNavReportRequestDto
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("fromDate")]
    public DateTime? FromDate { get; init; }

    [JsonPropertyName("toDate")]
    public DateTime? ToDate { get; init; }

    // Legacy compatibility: accepted but ignored for new bundle reports.
    [JsonPropertyName("format")]
    public string? Format { get; init; }
}

public sealed record NavReportSpreadsheetPreviewDto
{
    [JsonPropertyName("sheetName")]
    public string SheetName { get; init; } = "NAV History";

    [JsonPropertyName("columns")]
    public IReadOnlyList<string> Columns { get; init; } = [];

    [JsonPropertyName("rows")]
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; init; } = [];
}

public sealed class NavReportArtifactDto
{
    [JsonPropertyName("format")]
    public string Format { get; init; } = default!;

    [JsonPropertyName("contentType")]
    public string ContentType { get; init; } = default!;

    [JsonPropertyName("hasPreview")]
    public bool HasPreview { get; init; }
}

public class NavReportSummaryDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }

    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("fundName")]
    public string FundName { get; init; } = default!;

    [JsonPropertyName("valuationDate")]
    public DateTime ValuationDate { get; init; }

    [JsonPropertyName("fromDate")]
    public DateTime? FromDate { get; init; }

    [JsonPropertyName("toDate")]
    public DateTime? ToDate { get; init; }

    [JsonPropertyName("format")]
    public string Format { get; init; } = "bundle";

    [JsonPropertyName("status")]
    public string Status { get; init; } = "Draft";

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("createdBy")]
    public Guid CreatedBy { get; init; }

    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }

    [JsonPropertyName("publishedAtUtc")]
    public DateTime? PublishedAtUtc { get; init; }

    [JsonPropertyName("publishedBy")]
    public Guid? PublishedBy { get; init; }

    [JsonPropertyName("availableFormats")]
    public IReadOnlyList<string> AvailableFormats { get; init; } = [];

    [JsonPropertyName("isLegacySingleFormat")]
    public bool IsLegacySingleFormat { get; init; }
}

public sealed class NavReportDetailDto : NavReportSummaryDto
{
    [JsonPropertyName("artifacts")]
    public IReadOnlyList<NavReportArtifactDto> Artifacts { get; init; } = [];
}

public sealed class NavReportArtifactContentDto
{
    public byte[] FileBytes { get; init; } = [];

    public string ContentType { get; init; } = "application/octet-stream";

    public string Format { get; init; } = default!;

    public NavReportSpreadsheetPreviewDto? SpreadsheetPreview { get; init; }
}

public sealed record NavReportsListResponseDto
{
    [JsonPropertyName("items")]
    public IReadOnlyList<NavReportSummaryDto> Items { get; init; } = [];

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; }
}
