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

    [JsonPropertyName("format")]
    public string Format { get; init; } = "html";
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
    public string Format { get; init; } = "html";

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
}

public sealed class NavReportDetailDto : NavReportSummaryDto
{
    [JsonPropertyName("fileBytes")]
    public byte[]? FileBytes { get; init; }

    [JsonPropertyName("contentType")]
    public string? ContentType { get; init; }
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