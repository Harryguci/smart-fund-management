using Microsoft.Extensions.Options;
using NotificationService.Api.Options;

namespace NotificationService.Api.Services;

public interface IFinanceStaffRoleResolver
{
    IReadOnlyList<string> GetFinanceStaffRoles();
    IReadOnlyList<string> GetNewInvestorSpecialistRoles();
}

public sealed class FinanceStaffRoleResolver : IFinanceStaffRoleResolver
{
    private readonly NotificationTargetOptions _options;

    public FinanceStaffRoleResolver(IOptions<NotificationTargetOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<string> GetFinanceStaffRoles() => NormalizeRoles(_options.FinanceStaffRoles);

    public IReadOnlyList<string> GetNewInvestorSpecialistRoles() =>
        NormalizeRoles(_options.NewInvestorSpecialistRoles);

    private static string[] NormalizeRoles(IEnumerable<string> roles) =>
        roles
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
