using System.Security.Claims;

namespace AuditService.Api;

/// <summary>
/// Resolves the acting user from validated JWT claims for audit integrity.
/// When a claim-based user id is present, it overrides client-supplied <c>userId</c> / <c>userName</c> on <c>POST /api/audit/log</c>.
/// </summary>
public static class AuditActor
{
    public static string? GetUserId(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        return user.FindFirst("sub")?.Value
               ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? user.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
    }

    public static string? GetUserName(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        return user.FindFirst("name")?.Value
               ?? user.FindFirst("preferred_username")?.Value
               ?? user.FindFirst(ClaimTypes.Name)?.Value
               ?? user.FindFirst("unique_name")?.Value;
    }
}
