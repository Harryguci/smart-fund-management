using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace EkycService.Registration;

public class RegistrationVerificationAttempt : FullAuditedEntity<Guid>
{
    public Guid SessionId { get; set; }
    public string Direction { get; set; } = string.Empty;
    public bool Succeeded { get; set; }
    public float SimilarityScore { get; set; }
    public byte[]? ImageBytes { get; set; }
    public RegistrationSession? Session { get; set; }

    protected RegistrationVerificationAttempt()
    {
    }

    public RegistrationVerificationAttempt(Guid id)
        : base(id)
    {
    }
}
