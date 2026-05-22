using System.Linq;
using System.Security.Claims;

namespace NotificationService.Api.Auth;

internal static class PermissionClaims
{
    /// <summary>
    /// Roles seeded with SmartFund.Notifications.Admin in Identity. Used when the access token includes <c>roles</c>
    /// but not individual permission claims (common for SPA tokens).
    /// </summary>
    private static readonly HashSet<string> FinanceStaffRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "FinanceSpecialist",
        "Backoffice",
        "Account",
        "Admin",
        "admin"
    };

    /// <summary>Matches ABP / OpenIddict permission claims on access tokens.</summary>
    public static bool UserHasPermission(ClaimsPrincipal? user, string permission)
    {
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(permission))
        {
            return false;
        }

        foreach (var claim in user.Claims)
        {
            if (claim.Value != permission)
            {
                continue;
            }

            var t = claim.Type;
            if (t.Equals("permission", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (t.EndsWith("/permission", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (t.Equals("http://www.abp.io/security/claims/permission", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Broadcast authorization: permission claim <b>or</b> finance staff role claim (aligned with gateway specialist/admin policies).
    /// </summary>
    public static bool UserCanPostNotificationBroadcast(ClaimsPrincipal? user, string notificationsAdminPermission)
    {
        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (UserHasPermission(user, notificationsAdminPermission))
        {
            return true;
        }

        return HasFinanceStaffRole(user);
    }

    public static bool HasFinanceStaffRole(ClaimsPrincipal user)
    {
        foreach (var claim in user.Claims)
        {
            if (!JwtRoleClaims.IsRoleClaimType(claim.Type))
            {
                continue;
            }

            foreach (var part in JwtRoleClaims.ExpandRoleValues(claim.Value))
            {
                var v = part.Trim();
                if (string.IsNullOrEmpty(v))
                {
                    continue;
                }

                if (FinanceStaffRoles.Contains(v))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static int CountRoleClaims(ClaimsPrincipal user) =>
        user.Claims.Count(c => JwtRoleClaims.IsRoleClaimType(c.Type));
}
