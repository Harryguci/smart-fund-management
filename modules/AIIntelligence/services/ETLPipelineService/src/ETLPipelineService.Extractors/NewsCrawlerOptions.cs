namespace ETLPipelineService.Extractors;

/// <summary>
/// Configuration for NewsCrawlerService HTTP extraction.
/// </summary>
public sealed class NewsCrawlerOptions
{
    public const string SectionName = "NewsCrawler";

    public string ApiBaseUrl { get; set; } = "http://localhost:8007";

    public bool UseDatabase { get; set; }

    public int PageSize { get; set; } = 200;

    /// <summary>
    /// Maximum API pages per pipeline run. 0 = unlimited (full backfill).
    /// </summary>
    public int MaxPagesPerRun { get; set; }
}
