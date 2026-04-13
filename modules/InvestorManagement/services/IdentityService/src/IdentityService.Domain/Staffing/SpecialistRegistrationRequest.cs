using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace IdentityService.Staffing;

public class SpecialistRegistrationRequest : FullAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; protected set; }

    public string Department { get; protected set; } = string.Empty;

    public string Reason { get; protected set; } = string.Empty;

    public SpecialistRegistrationStatus Status { get; protected set; }

    public Guid? ProcessedByUserId { get; protected set; }

    public DateTime? ProcessedAt { get; protected set; }

    protected SpecialistRegistrationRequest()
    {
    }

    public SpecialistRegistrationRequest(
        Guid id,
        Guid userId,
        string department,
        string reason)
        : base(id)
    {
        UserId = userId;
        Department = department;
        Reason = reason;
        Status = SpecialistRegistrationStatus.Pending;
    }

    public void Approve(Guid processedByUserId)
    {
        Status = SpecialistRegistrationStatus.Approved;
        ProcessedByUserId = processedByUserId;
        ProcessedAt = DateTime.UtcNow;
    }

    public void Reject(Guid processedByUserId)
    {
        Status = SpecialistRegistrationStatus.Rejected;
        ProcessedByUserId = processedByUserId;
        ProcessedAt = DateTime.UtcNow;
    }
}
