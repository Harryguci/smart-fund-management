namespace NotificationService.Api.Options;

public sealed class NotificationTargetOptions
{
    public const string SectionName = "NotificationTargets";

    public string[] NewInvestorSpecialistRoles { get; set; } = ["FinanceSpecialist", "Backoffice", "Admin", "specialist"];

    public string[] FinanceStaffRoles { get; set; } =
        ["FinanceSpecialist", "Backoffice", "Admin", "specialist", "admin"];
}
