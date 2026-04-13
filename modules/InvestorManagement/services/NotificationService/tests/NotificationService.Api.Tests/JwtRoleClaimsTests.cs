using System.Security.Claims;
using NotificationService.Api.Auth;
using Xunit;

namespace NotificationService.Api.Tests;

public class JwtRoleClaimsTests
{
    [Fact]
    public void GetNormalizedRoleKeys_splits_json_array_in_role_claim()
    {
        var id = new ClaimsIdentity(
            [new Claim("role", """["Investor","Other"]""")],
            authenticationType: "Bearer");
        var user = new ClaimsPrincipal(id);

        var keys = JwtRoleClaims.GetNormalizedRoleKeys(user);

        Assert.Contains("investor", keys);
        Assert.Contains("other", keys);
    }

    [Fact]
    public void GetNormalizedRoleKeys_handles_roles_claim_type_plural()
    {
        var id = new ClaimsIdentity(
            [new Claim("roles", "Investor")],
            authenticationType: "Bearer");
        var user = new ClaimsPrincipal(id);

        var keys = JwtRoleClaims.GetNormalizedRoleKeys(user);

        Assert.Single(keys);
        Assert.Equal("investor", keys[0]);
    }

    [Fact]
    public void ExpandRoleValues_plain_string_unchanged()
    {
        var parts = JwtRoleClaims.ExpandRoleValues(" FinanceSpecialist ").ToArray();
        Assert.Single(parts);
        Assert.Equal("FinanceSpecialist", parts[0]);
    }
}
