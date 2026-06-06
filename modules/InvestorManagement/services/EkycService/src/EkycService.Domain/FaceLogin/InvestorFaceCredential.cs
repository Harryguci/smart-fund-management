using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace EkycService.FaceLogin;

public class InvestorFaceCredential : FullAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public byte[] FaceTemplate { get; private set; } = Array.Empty<byte>();
    public Guid SourceRegistrationSessionId { get; private set; }
    public DateTime EnrolledAt { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public bool IsActive { get; private set; }

    protected InvestorFaceCredential()
    {
    }

    public InvestorFaceCredential(
        Guid id,
        Guid userId,
        byte[] faceTemplate,
        Guid sourceRegistrationSessionId)
        : base(id)
    {
        UserId = userId;
        FaceTemplate = faceTemplate;
        SourceRegistrationSessionId = sourceRegistrationSessionId;
        EnrolledAt = DateTime.UtcNow;
        IsActive = true;
    }

    public void MarkUsed()
    {
        LastUsedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void ReplaceTemplate(byte[] faceTemplate, Guid sourceRegistrationSessionId)
    {
        FaceTemplate = faceTemplate;
        SourceRegistrationSessionId = sourceRegistrationSessionId;
        EnrolledAt = DateTime.UtcNow;
        IsActive = true;
    }
}
