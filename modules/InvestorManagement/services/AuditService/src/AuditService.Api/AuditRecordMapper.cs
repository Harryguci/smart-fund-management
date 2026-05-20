using AuditService.Api.Contracts;
using SmartFund.Audit.Contracts;

namespace AuditService.Api;

internal static class AuditRecordMapper
{
    public static CreateAuditEntryRequestDto ToDto(AuditRecordRequest request) =>
        new()
        {
            UserId = request.UserId,
            UserName = request.UserName,
            Action = request.Action,
            EntityType = ToDtoEntityType(request.EntityType),
            EntityId = request.EntityId,
            EntityDisplay = request.EntityDisplay,
            Details = request.Details,
            Result = request.Result,
            Timestamp = request.Timestamp,
        };

    public static AuditRecordRequest ToContract(CreateAuditEntryRequestDto request) =>
        new()
        {
            UserId = request.UserId,
            UserName = request.UserName,
            Action = request.Action,
            EntityType = ToContractEntityType(request.EntityType),
            EntityId = request.EntityId,
            EntityDisplay = request.EntityDisplay,
            Details = request.Details,
            Result = request.Result,
            Timestamp = request.Timestamp,
        };

    private static AuditEntityTypeDto ToDtoEntityType(AuditEntityType entityType) =>
        entityType switch
        {
            AuditEntityType.Fund => AuditEntityTypeDto.Fund,
            AuditEntityType.Investor => AuditEntityTypeDto.Investor,
            AuditEntityType.Transaction => AuditEntityTypeDto.Transaction,
            AuditEntityType.Compliance => AuditEntityTypeDto.Compliance,
            AuditEntityType.System => AuditEntityTypeDto.System,
            _ => AuditEntityTypeDto.System,
        };

    private static AuditEntityType ToContractEntityType(AuditEntityTypeDto entityType) =>
        entityType switch
        {
            AuditEntityTypeDto.Fund => AuditEntityType.Fund,
            AuditEntityTypeDto.Investor => AuditEntityType.Investor,
            AuditEntityTypeDto.Transaction => AuditEntityType.Transaction,
            AuditEntityTypeDto.Compliance => AuditEntityType.Compliance,
            AuditEntityTypeDto.System => AuditEntityType.System,
            _ => AuditEntityType.System,
        };
}
