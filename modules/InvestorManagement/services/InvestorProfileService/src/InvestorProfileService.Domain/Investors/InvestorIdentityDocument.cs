using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace InvestorProfileService.Investors;

/// <summary>
/// Stores metadata for an identity document uploaded at investor registration.
/// </summary>
public class InvestorIdentityDocument : FullAuditedAggregateRoot<Guid>
{
    public Guid InvestorId { get; protected set; }

    public string OriginalFileName { get; protected set; } = string.Empty;

    public string ContentType { get; protected set; } = string.Empty;

    /// <summary>Blob name in the configured ABP blob container.</summary>
    public string StorageRelativePath { get; protected set; } = string.Empty;

    public long SizeBytes { get; protected set; }

    protected InvestorIdentityDocument()
    {
    }

    public InvestorIdentityDocument(
        Guid id,
        Guid investorId,
        string originalFileName,
        string contentType,
        string storageRelativePath,
        long sizeBytes)
        : base(id)
    {
        InvestorId = investorId;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        StorageRelativePath = storageRelativePath;
        SizeBytes = sizeBytes;
    }
}
