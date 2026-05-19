using System.Security.Claims;

namespace PaymentService.Api.Auth;

public static class PaymentAuthRoles
{
    public static readonly string[] FinanceStaffRoles =
    [
        "Admin",
        "admin",
        "specialist",
        "FinanceSpecialist",
        "Backoffice",
        "Account"
    ];

    public static bool IsFinanceStaff(ClaimsPrincipal user) =>
        FinanceStaffRoles.Any(user.IsInRole);
}
