using System.Security.Claims;
using System.Text.Json;

namespace NotificationService.Api.Auth;

/// <summary>
/// Normalizes role names from JWTs (ABP / OpenIddict may use multiple claim types or JSON arrays).
/// </summary>
internal static class JwtRoleClaims
{
    public static bool IsRoleClaimType(string type)
    {
        if (string.IsNullOrEmpty(type))
        {
            return false;
        }

        return type.Equals("role", StringComparison.OrdinalIgnoreCase)
               || type.Equals("roles", StringComparison.OrdinalIgnoreCase)
               || type.Equals(ClaimTypes.Role, StringComparison.OrdinalIgnoreCase)
               || type.EndsWith("/claims/role", StringComparison.OrdinalIgnoreCase)
               || type.EndsWith("/role", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Splits a claim value into role names (handles JSON arrays like <c>["Investor"]</c>).
    /// </summary>
    public static IEnumerable<string> ExpandRoleValues(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        var v = raw.Trim();
        if (v.StartsWith('[') && TryParseRoleJsonArray(v, out var fromJson) && fromJson.Count > 0)
        {
            return fromJson;
        }

        return [v];
    }

    private static bool TryParseRoleJsonArray(string json, out List<string> roles)
    {
        roles = [];
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind == JsonValueKind.String)
                {
                    var s = el.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        roles.Add(s!);
                    }
                }
            }

            return roles.Count > 0;
        }
        catch (JsonException)
        {
            roles = [];
            return false;
        }
    }

    /// <summary>Lowercase keys used in <c>notifications.recipient_key</c> for role rows.</summary>
    public static IReadOnlyList<string> GetNormalizedRoleKeys(ClaimsPrincipal user)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var claim in user.Claims)
        {
            if (!IsRoleClaimType(claim.Type))
            {
                continue;
            }

            foreach (var part in ExpandRoleValues(claim.Value))
            {
                var k = part.Trim().ToLowerInvariant();
                if (k.Length > 0)
                {
                    set.Add(k);
                }
            }
        }

        return set.ToArray();
    }
}
