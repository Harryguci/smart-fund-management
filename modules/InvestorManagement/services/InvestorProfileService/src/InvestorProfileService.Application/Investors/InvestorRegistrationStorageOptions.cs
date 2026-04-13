using System.Collections.Generic;

namespace InvestorProfileService.Investors;

public class InvestorRegistrationStorageOptions
{
    public const string SectionName = "InvestorRegistration";

    /// <summary>Maximum upload size in bytes (default 10 MiB).</summary>
    public long MaxFileBytes { get; set; } = 10 * 1024 * 1024;

    public HashSet<string> AllowedContentTypes { get; set; } =
    [
        "image/jpeg",
        "image/png",
        "application/pdf"
    ];
}
