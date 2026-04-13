using System.Security.Claims;

namespace MarketDataService.Api.Auth;

internal static class PermissionClaims
{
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
}
