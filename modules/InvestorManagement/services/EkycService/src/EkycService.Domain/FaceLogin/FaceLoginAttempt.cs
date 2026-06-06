using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace EkycService.FaceLogin;

public class FaceLoginAttempt : CreationAuditedEntity<Guid>
{
    public Guid? UserId { get; private set; }
    public string UserNameNormalized { get; private set; } = string.Empty;
    public bool Succeeded { get; private set; }
    public float? SimilarityScore { get; private set; }
    public string? ClientIp { get; private set; }

    protected FaceLoginAttempt()
    {
    }

    public FaceLoginAttempt(
        Guid id,
        Guid? userId,
        string userNameNormalized,
        bool succeeded,
        float? similarityScore,
        string? clientIp)
        : base(id)
    {
        UserId = userId;
        UserNameNormalized = userNameNormalized;
        Succeeded = succeeded;
        SimilarityScore = similarityScore;
        ClientIp = clientIp;
    }
}
