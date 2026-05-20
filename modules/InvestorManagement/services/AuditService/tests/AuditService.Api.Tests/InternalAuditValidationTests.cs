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
}
