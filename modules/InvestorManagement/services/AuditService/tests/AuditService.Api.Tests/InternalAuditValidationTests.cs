using AuditService.Api;
using SmartFund.Audit.Contracts;

namespace AuditService.Api.Tests;

public class InternalAuditValidationTests
{
    [Fact]
    public void Validate_returns_bad_request_when_userId_missing()
    {
        var result = InternalAuditValidation.Validate(new AuditRecordRequest
        {
            UserId = "",
            Action = "Test",
            EntityType = AuditEntityType.System,
            EntityId = "e1",
        });

        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_returns_null_for_valid_request()
    {
        var result = InternalAuditValidation.Validate(new AuditRecordRequest
        {
            UserId = "u1",
            Action = "Test",
            EntityType = AuditEntityType.System,
            EntityId = "e1",
        });

        Assert.Null(result);
    }

    [Fact]
    public void Normalize_trims_internal_audit_fields()
    {
        var normalized = InternalAuditValidation.Normalize(new AuditRecordRequest
        {
            UserId = " u1 ",
            UserName = " Audit Bot ",
            Action = " Payment.DepositConfirmed ",
            EntityType = AuditEntityType.System,
            EntityId = " e1 ",
            EntityDisplay = " Deposit ",
            Details = " {\"amount\":1} ",
            Result = " Success ",
        });

        Assert.Equal("u1", normalized.UserId);
        Assert.Equal("Audit Bot", normalized.UserName);
        Assert.Equal("Payment.DepositConfirmed", normalized.Action);
        Assert.Equal("e1", normalized.EntityId);
        Assert.Equal("Deposit", normalized.EntityDisplay);
        Assert.Equal("{\"amount\":1}", normalized.Details);
        Assert.Equal("Success", normalized.Result);
    }
}
