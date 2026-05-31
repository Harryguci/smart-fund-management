using AuditService.Api;
using AuditService.Api.Contracts;

namespace AuditService.Api.Tests;

public class AdminAuditValidationTests
{
    [Fact]
    public void Validate_returns_bad_request_when_action_missing()
    {
        var result = AdminAuditValidation.Validate(new CreateAuditEntryRequestDto
        {
            UserId = "u1",
            Action = "",
            EntityType = AuditEntityTypeDto.System,
            EntityId = "e1",
        });

        Assert.NotNull(result);
    }

    [Fact]
    public void Normalize_trims_admin_audit_fields()
    {
        var normalized = AuditStreamQuery.Normalize(new CreateAuditEntryRequestDto
        {
            UserId = " u1 ",
            UserName = " Jane Admin ",
            Action = " WalletAdjustment ",
            EntityType = AuditEntityTypeDto.Transaction,
            EntityId = " tx-1 ",
            EntityDisplay = " Investor A ",
            Details = " {\"ok\":true} ",
            Result = " Success ",
        });

        Assert.Equal("u1", normalized.UserId);
        Assert.Equal("Jane Admin", normalized.UserName);
        Assert.Equal("WalletAdjustment", normalized.Action);
        Assert.Equal("tx-1", normalized.EntityId);
        Assert.Equal("Investor A", normalized.EntityDisplay);
        Assert.Equal("{\"ok\":true}", normalized.Details);
        Assert.Equal("Success", normalized.Result);
    }
}
