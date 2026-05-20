using System.Security.Claims;
using AuditService.Api;
using AuditService.Api.Contracts;

namespace AuditService.Api.Tests;

public class AuditActorTests
{
    [Fact]
    public void MergeActorFromClaims_overrides_body_user_when_sub_present()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", "jwt-user-1"),
                new Claim("name", "Jane Admin"),
            ],
            authenticationType: "Bearer"));

        var body = new CreateAuditEntryRequestDto
        {
            UserId = "client-sent-wrong",
            UserName = "Client",
            Action = "Test",
            EntityType = AuditEntityTypeDto.System,
            EntityId = "e1",
        };

        var merged = AuditStreamQuery.MergeActorFromClaims(body, user);
        Assert.Equal("jwt-user-1", merged.UserId);
        Assert.Equal("Jane Admin", merged.UserName);
        Assert.Equal("Test", merged.Action);
        Assert.Equal("e1", merged.EntityId);
    }

    [Fact]
    public void MergeActorFromClaims_keeps_body_when_not_authenticated()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity());
        var body = new CreateAuditEntryRequestDto
        {
            UserId = "u1",
            Action = "Test",
            EntityType = AuditEntityTypeDto.System,
            EntityId = "e1",
        };

        var merged = AuditStreamQuery.MergeActorFromClaims(body, user);
        Assert.Equal("u1", merged.UserId);
    }
}
