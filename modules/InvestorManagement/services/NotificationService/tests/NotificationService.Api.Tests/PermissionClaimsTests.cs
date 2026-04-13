using System.Security.Claims;
using NotificationService.Api.Auth;
using NotificationService.Api.Services;
using Xunit;

namespace NotificationService.Api.Tests;

public class PermissionClaimsTests
{
    private const string Perm = NotificationBroadcastService.NotificationsAdminPermission;

    [Fact]
    public void UserCanPostNotificationBroadcast_Allows_FinanceSpecialist_Role_Claim()
    {
        var id = new ClaimsIdentity(
            [new Claim("role", "FinanceSpecialist")],
            authenticationType: "Bearer");
        var user = new ClaimsPrincipal(id);

        Assert.True(PermissionClaims.UserCanPostNotificationBroadcast(user, Perm));
    }

    [Fact]
    public void UserCanPostNotificationBroadcast_Allows_FinanceSpecialist_Inside_Json_Role_Array()
    {
        var id = new ClaimsIdentity(
            [new Claim("role", """["FinanceSpecialist"]""")],
            authenticationType: "Bearer");
        var user = new ClaimsPrincipal(id);

        Assert.True(PermissionClaims.UserCanPostNotificationBroadcast(user, Perm));
    }

    [Fact]
    public void UserCanPostNotificationBroadcast_Allows_Permission_Claim()
    {
        var id = new ClaimsIdentity(
            [new Claim("permission", Perm)],
            authenticationType: "Bearer");
        var user = new ClaimsPrincipal(id);

        Assert.True(PermissionClaims.UserCanPostNotificationBroadcast(user, Perm));
    }

    [Fact]
    public void UserCanPostNotificationBroadcast_Denies_When_No_Permission_Or_Staff_Role()
    {
        var id = new ClaimsIdentity(
            [new Claim("role", "Investor")],
            authenticationType: "Bearer");
        var user = new ClaimsPrincipal(id);

        Assert.False(PermissionClaims.UserCanPostNotificationBroadcast(user, Perm));
    }

    [Fact]
    public void UserCanPostNotificationBroadcast_Denies_Unauthenticated()
    {
        var id = new ClaimsIdentity(); // not authenticated
        var user = new ClaimsPrincipal(id);

        Assert.False(PermissionClaims.UserCanPostNotificationBroadcast(user, Perm));
    }
}
