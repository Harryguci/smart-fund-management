namespace NotificationService.Api.Options;

public sealed class NotificationTargetOptions
{
    public const string SectionName = "NotificationTargets";

    public string[] NewInvestorSpecialistRoles { get; set; } = DefaultFinanceStaffRoles;

    public string[] FinanceStaffRoles { get; set; } = DefaultFinanceStaffRoles;

    public static readonly string[] DefaultFinanceStaffRoles =
        ["FinanceSpecialist", "Backoffice", "Account", "Admin", "admin"];
}
