namespace NotificationService.Api.Options;

public sealed class BroadcastOptions
{
    public const string SectionName = "Broadcast";

    /// <summary>
    /// Role names for target &quot;all&quot; (stored lowercased by ingestion). Default should include Investor for retail users.
    /// </summary>
    public string[] AllUserRoles { get; set; } = ["Investor"];
}
