namespace NotificationService.Api.Options;

public sealed class NotificationTargetOptions
{
    public const string SectionName = "NotificationTargets";
    public string[] NewInvestorSpecialistRoles { get; set; } = ["specialist", "admin"];
}
